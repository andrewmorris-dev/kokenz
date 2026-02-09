using FluentValidation;
using Kokenz.Web.Modules.Auth.Data;
using Kokenz.Web.Modules.Auth.Domain.Model;
using Kokenz.Web.Platform.Core.Data.Entities;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Kokenz.Web.Platform.Core.Outbox;
using Kokenz.Web.Shared.Auth.Users;
using Kokenz.Web.Shared.Auth.Users.Events;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Kokenz.Web.Modules.Auth.App.Profiles;

internal class CreateParentProfile : Kokenz.Web.Shared.Auth.Profiles.CreateParentProfile
{
    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/auth/profiles/parent", async (HandlerInvoker handler, Request request, CancellationToken cancellationToken) =>
                {
                    var response = await handler.Execute<Request, Response>(request, cancellationToken);
                    return response.Created
                        ? Results.Created($"/api/auth/profiles/{response.ProfileId:N}", response)
                        : Results.Ok(response);
                })
                .WithModuleName<CreateParentProfile>()
                .WithTags("Auth")
                .RequireAuthorization();
        }
    }

    internal sealed class Handler(
        IModuleDb db,
        UserManager<AppUser> userManager,
        IOutboxQueue outbox,
        ILogger<CreateParentProfile> logger,
        IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Response>
    {
        public async Task<Response> Execute(Request request, CancellationToken cancellationToken)
        {
            var userId = RequireUserId();
            var user = await RequireUserAsync(userId);

            var household = await db.Households
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(candidate => candidate.OwnerUserId == userId && candidate.DeletedOn == null, cancellationToken);

            if (household is null)
            {
                household = Household.Create(userId);
                db.Households.Add(household);
            }

            var hasMembership = await db.HouseholdMembers
                .AnyAsync(candidate => candidate.HouseholdId == household.Id && candidate.UserId == userId, cancellationToken);

            if (!hasMembership)
            {
                db.HouseholdMembers.Add(HouseholdMember.Create(household.Id, userId, HouseholdMemberRole.Owner));
            }

            var normalizedName = request.Name.Trim();
            var existing = await db.Profiles
                .IgnoreQueryFilters()
                .Where(profile =>
                    profile.HouseholdId == household.Id
                    && profile.Type == ProfileType.Parent
                    && profile.DeletedOn == null)
                .SingleOrDefaultAsync(profile => profile.DisplayName == normalizedName, cancellationToken);

            if (existing is not null)
            {
                return new Response(existing.Id, false);
            }

            var profile = Profile.CreateParent(household.Id, request.Name);
            db.Profiles.Add(profile);
            await db.SaveChangesAsync(cancellationToken);
            await TryRecordWelcomeMilestoneAsync(user, cancellationToken);

            return new Response(profile.Id, true);
        }

        private Guid RequireUserId()
        {
            if (string.IsNullOrWhiteSpace(Context.UserId) || !Guid.TryParse(Context.UserId, out var userId))
            {
                throw new InvalidOperationException("Authenticated user id is required.");
            }

            return userId;
        }

        private async Task<AppUser> RequireUserAsync(Guid userId)
        {
            var user = await userManager.FindByIdAsync(userId.ToString());
            if (user is null)
            {
                throw new InvalidOperationException("Authenticated user could not be resolved.");
            }

            return user;
        }

        private async Task TryRecordWelcomeMilestoneAsync(AppUser user, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(user.Email))
            {
                return;
            }

            var milestone = UserOnboardingMilestones.WelcomeEligible;
            var key = UserOnboardingMilestones.AttributeKey(milestone);

            var alreadyRecorded = await db.GenericAttributes
                .Where(attribute =>
                    attribute.EntityId == user.Id &&
                    attribute.KeyGroup == UserOnboardingMilestones.AttributeGroup &&
                    attribute.Key == key)
                .AnyAsync(cancellationToken);

            if (alreadyRecorded)
            {
                return;
            }

            try
            {
                db.GenericAttributes.Add(new GenericAttribute
                {
                    EntityId = user.Id,
                    KeyGroup = UserOnboardingMilestones.AttributeGroup,
                    Key = key,
                    Type = typeof(DateTimeOffset).FullName ?? "System.DateTimeOffset",
                    Value = DateTimeOffset.UtcNow.ToString("O")
                });

                outbox.Enqueue(new UserOnboardingMilestoneReached(
                    user.Id,
                    user.Email,
                    milestone,
                    DateTimeOffset.UtcNow));

                await db.SaveChangesAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                if (logger.IsEnabled(LogLevel.Warning))
                {
                    logger.LogWarning(ex, "Failed to record onboarding milestone {Milestone} for user {UserId}.", milestone, user.Id);
                }
            }
        }
    }

    internal sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(request => request.Name)
                .NotEmpty()
                .Must(name => !string.IsNullOrWhiteSpace(name))
                .MaximumLength(Profile.Rules.NameMaxLength);
        }
    }
}
