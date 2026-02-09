using Kokenz.Web.Modules.Auth.Data;
using Kokenz.Web.Modules.Auth.App.Problems;
using Kokenz.Web.Modules.Auth.Domain.Model;
using Kokenz.Web.Platform.Core.Identity;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Auth.App.Profiles;

/// <summary>
/// Auth module use case for disabling a child profile.
/// </summary>
internal class DisableChildProfile : Kokenz.Web.Shared.Auth.Profiles.DisableChildProfile
{
    /// <summary>
    /// Registers the Auth module HTTP endpoint for disabling child profiles.
    /// </summary>
    public sealed class Endpoint : IEndpointRegistrar
    {
        /// <summary>
        /// Maps <c>POST /api/auth/profiles/{profileId}/disable</c>.
        /// </summary>
        /// <remarks>
        /// This is a module API endpoint (not the Gateway BFF). Failures are mapped to RFC7807 <c>ProblemDetails</c>.
        /// </remarks>
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/auth/profiles/{profileId:guid}/disable",
                    async (HandlerInvoker handler, Guid profileId, CancellationToken cancellationToken) =>
                    {
                        var response = await handler.Execute<Request, Response>(
                            new Request(profileId),
                            cancellationToken);

                        return Results.Ok(response);
                    })
                .WithModuleName<DisableChildProfile>()
                .WithTags("Auth")
                .RequireAuthorization(IdentityPolicyNames.ParentProfile);
        }
    }

    /// <summary>
    /// Deactivates the requested child profile within the active household context.
    /// </summary>
    internal sealed class Handler(IModuleDb db, IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Response>
    {
        /// <summary>
        /// Disables the specified child profile.
        /// </summary>
        /// <param name="request">The disable request.</param>
        /// <param name="cancellationToken">Token used to cancel the operation.</param>
        /// <returns>The updated profile id and active status.</returns>
        /// <exception cref="InvalidOperationException">Thrown when required authentication/household context is not available.</exception>
        public async Task<Response> Execute(Request request, CancellationToken cancellationToken)
        {
            var userId = RequireUserId();
            var householdId = RequireHouseholdId();
            var profile = await db.Profiles
                .IgnoreQueryFilters()
                .SingleOrDefaultAsync(
                    candidate => candidate.HouseholdId == householdId && candidate.Id == request.ProfileId,
                    cancellationToken);

            if (profile is null || profile.DeletedOn is not null)
            {
                throw new ProfileNotFoundException(request.ProfileId);
            }

            if (profile.Type != ProfileType.Child)
            {
                throw new OnlyChildProfilesCanBeDisabledException(request.ProfileId);
            }

            profile.Deactivate(userId);
            await db.SaveChangesAsync(cancellationToken);

            return new Response(profile.Id, false);
        }

        private Guid RequireUserId()
        {
            if (string.IsNullOrWhiteSpace(Context.UserId) || !Guid.TryParse(Context.UserId, out var userId))
            {
                throw new InvalidOperationException("Authenticated user id is required.");
            }

            return userId;
        }

        private Guid RequireHouseholdId()
        {
            if (Context.HouseholdId is not { } householdId || householdId == Guid.Empty)
            {
                throw new InvalidOperationException("Active household context is required.");
            }

            return householdId;
        }
    }

    /// <summary>
    /// Validates a <see cref="Request"/> prior to handler execution.
    /// </summary>
    internal sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(request => request.ProfileId)
                .NotEmpty();
        }
    }
}


