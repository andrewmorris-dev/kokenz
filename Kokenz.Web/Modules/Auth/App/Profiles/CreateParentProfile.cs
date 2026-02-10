using FluentValidation;
using Kokenz.Web.Modules.Auth.Data;
using Kokenz.Web.Modules.Auth.Domain.Model;
using Kokenz.Web.Platform.Core.Data.Entities;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Kokenz.Web.Platform.Core.Outbox;
using Kokenz.Web.Shared.Auth.Profiles;
using Kokenz.Web.Shared.Auth.Users;
using Kokenz.Web.Shared.Auth.Users.Events;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Kokenz.Web.Modules.Auth.App.Profiles;

/// <summary>
/// Auth module use case for creating a parent profile for the current user.
/// </summary>
/// <remarks>
/// Creates the household (if missing) and ensures the user is a household member before creating the parent profile.
/// </remarks>
internal class CreateParentProfile : Kokenz.Web.Shared.Auth.Profiles.CreateParentProfile
{
    /// <summary>
    /// Registers the Auth module HTTP endpoint for creating parent profiles.
    /// </summary>
    public sealed class Endpoint : IEndpointRegistrar
    {
        /// <summary>
        /// Maps <c>POST /api/auth/profiles/parent</c>.
        /// </summary>
        /// <remarks>
        /// This is a module API endpoint (not the Gateway BFF). Failures are mapped to RFC7807 <c>ProblemDetails</c>.
        /// Returns <c>201 Created</c> when a new profile is created, otherwise <c>200 OK</c> when an existing profile is reused.
        /// </remarks>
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

    /// <summary>
    /// Creates a parent profile and persists it to the Auth module database.
    /// </summary>
    /// <remarks>
    /// Also attempts to record an onboarding milestone and enqueue an outbox event; failures in that secondary step are logged and
    /// do not fail the profile creation.
    /// </remarks>
    internal sealed class Handler(
        IModuleDb db,
        UserManager<AppUser> userManager,
        IOutboxQueue outbox,
        ILogger<CreateParentProfile> logger,
        IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Response>
    {
        /// <summary>
        /// Creates a parent profile for the authenticated user when one does not already exist with the same display name.
        /// </summary>
        /// <param name="request">The create request.</param>
        /// <param name="cancellationToken">Token used to cancel the operation.</param>
        /// <returns>The parent profile id and whether it was newly created.</returns>
        /// <exception cref="InvalidOperationException">Thrown when the authenticated user cannot be resolved.</exception>
        public async Task<Response> Execute(Request request, CancellationToken cancellationToken)
        {
            var userId = RequireUserId();
            var user = await RequireUserAsync(userId);

            var household = await db.Households
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(candidate => candidate.OwnerUserId == userId && candidate.DeletedOn == null, cancellationToken);

            if (household is null)
            {
                household = Household.Create(userId, ProfileProvisioningDefaults.DefaultHouseholdName);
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

    /// <summary>
    /// Validates a <see cref="Request"/> prior to handler execution.
    /// </summary>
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
