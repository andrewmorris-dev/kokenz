using FluentValidation;
using Kokenz.Web.Modules.Auth.Data;
using Kokenz.Web.Modules.Auth.Domain.Model;
using Kokenz.Web.Platform.Core.Identity;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Auth.App.Profiles;

/// <summary>
/// Auth module use case for creating a child profile in the active household.
/// </summary>
internal class CreateChildProfile : Kokenz.Web.Shared.Auth.Profiles.CreateChildProfile
{
    /// <summary>
    /// Registers the Auth module HTTP endpoint for creating child profiles.
    /// </summary>
    public sealed class Endpoint : IEndpointRegistrar
    {
        /// <summary>
        /// Maps <c>POST /api/auth/profiles/children</c>.
        /// </summary>
        /// <remarks>
        /// This is a module API endpoint (not the Gateway BFF). Failures are mapped to RFC7807 <c>ProblemDetails</c>.
        /// </remarks>
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/auth/profiles/children", async (HandlerInvoker handler, Request request, CancellationToken cancellationToken) =>
                {
                    var response = await handler.Execute<Request, Response>(request, cancellationToken);
                    return Results.Created($"/api/auth/profiles/{response.ProfileId:N}", response);
                })
                .WithModuleName<CreateChildProfile>()
                .WithTags("Auth")
                .RequireAuthorization(IdentityPolicyNames.ParentProfile);
        }
    }

    /// <summary>
    /// Creates and persists a new child profile for the active household context.
    /// </summary>
    internal sealed class Handler(IModuleDb db, IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Response>
    {
        /// <summary>
        /// Creates a child profile for the authenticated user.
        /// </summary>
        /// <remarks>
        /// Uses the active household context when available; otherwise resolves a household from the user's membership.
        /// </remarks>
        /// <param name="request">The create request.</param>
        /// <param name="cancellationToken">Token used to cancel the operation.</param>
        /// <returns>The id of the newly created child profile.</returns>
        /// <exception cref="InvalidOperationException">Thrown when required authentication or household membership is not available.</exception>
        public async Task<Response> Execute(Request request, CancellationToken cancellationToken)
        {
            var userId = RequireUserId();
            var householdId = await ResolveHouseholdIdAsync(userId, cancellationToken);
            var profile = Profile.CreateChild(householdId, request.Name);
            db.Profiles.Add(profile);
            await db.SaveChangesAsync(cancellationToken);
            return new Response(profile.Id);
        }

        private Guid RequireUserId()
        {
            if (string.IsNullOrWhiteSpace(Context.UserId) || !Guid.TryParse(Context.UserId, out var userId))
            {
                throw new InvalidOperationException("Authenticated user id is required.");
            }

            return userId;
        }

        private async Task<Guid> ResolveHouseholdIdAsync(Guid userId, CancellationToken cancellationToken)
        {
            if (Context.HouseholdId is { } householdId && householdId != Guid.Empty)
            {
                return householdId;
            }

            var owned = await db.HouseholdMembers
                .Where(member => member.UserId == userId && member.Role == HouseholdMemberRole.Owner)
                .Select(member => (Guid?)member.HouseholdId)
                .FirstOrDefaultAsync(cancellationToken);

            if (owned.HasValue)
            {
                return owned.Value;
            }

            var any = await db.HouseholdMembers
                .Where(member => member.UserId == userId)
                .Select(member => (Guid?)member.HouseholdId)
                .FirstOrDefaultAsync(cancellationToken);

            return any ?? throw new InvalidOperationException("Household membership is required to create a child profile.");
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


