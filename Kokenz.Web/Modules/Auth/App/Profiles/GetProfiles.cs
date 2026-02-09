using Kokenz.Web.Modules.Auth.Data;
using Kokenz.Web.Modules.Auth.Services;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Kokenz.Web.Platform.Core.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Auth.App.Profiles;

/// <summary>
/// Auth module use case for listing profiles available to the authenticated user.
/// </summary>
internal class GetProfiles : Kokenz.Web.Shared.Auth.Profiles.GetProfiles
{
    /// <summary>
    /// Registers the Auth module HTTP endpoint for listing profiles.
    /// </summary>
    public sealed class Endpoint : IEndpointRegistrar
    {
        /// <summary>
        /// Maps <c>GET /api/auth/profiles</c>.
        /// </summary>
        /// <remarks>
        /// This is a module API endpoint (not the Gateway BFF). Failures are mapped to RFC7807 <c>ProblemDetails</c>.
        /// </remarks>
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapGet("/api/auth/profiles", async (HandlerInvoker handler, CancellationToken cancellationToken) =>
                {
                    var response = await handler.Execute<Request, Response>(new Request(), cancellationToken);
                    return Results.Ok(response);
                })
                .WithModuleName<GetProfiles>()
                .WithTags("Auth")
                .RequireAuthorization();
        }
    }

    /// <summary>
    /// Queries profiles and the current device session selection for the authenticated user.
    /// </summary>
    internal sealed class Handler(
        IModuleDbReadOnly db,
        IDeviceSessionTokenResolver tokenResolver,
        IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Response>
    {
        /// <summary>
        /// Loads the set of accessible profiles and the active profile id for the current device session (if any).
        /// </summary>
        /// <param name="_">Unused request payload.</param>
        /// <param name="cancellationToken">Token used to cancel the operation.</param>
        /// <returns>The response containing profile summaries and the active profile id.</returns>
        /// <exception cref="InvalidOperationException">Thrown when the authenticated user id is not available.</exception>
        public async Task<Response> Execute(Request _, CancellationToken cancellationToken)
        {
            var userId = RequireUserId();

            var profiles = await db.Profiles
                .IgnoreQueryFilters()
                .Join(
                    db.HouseholdMembers.Where(member => member.UserId == userId),
                    profile => profile.HouseholdId,
                    member => member.HouseholdId,
                    (profile, _) => profile)
                .Where(profile => profile.DeletedOn == null)
                .OrderBy(profile => profile.Type)
                .ThenBy(profile => profile.DisplayName)
                .ToListAsync(cancellationToken);

            var now = DateTimeOffset.UtcNow;
            var activeProfileId = await TryGetActiveProfileIdAsync(userId, cancellationToken);

            if (activeProfileId.HasValue && profiles.All(profile => profile.Id != activeProfileId.Value))
            {
                activeProfileId = null;
            }

            return new Response(
                profiles.Select(profile => new ProfileSummary(
                    profile.Id,
                    profile.DisplayName,
                    profile.Type.ToString().ToLowerInvariant(),
                    profile.InactivatedOn is null && profile.DeletedOn is null,
                    profile.RequiresPin,
                    profile.PinLockoutEnd is { } lockedUntil && lockedUntil > now))
                .ToList(),
                activeProfileId);
        }

        private Guid RequireUserId()
        {
            if (string.IsNullOrWhiteSpace(Context.UserId) || !Guid.TryParse(Context.UserId, out var userId))
            {
                throw new InvalidOperationException("Authenticated user id is required.");
            }

            return userId;
        }

        private async Task<Guid?> TryGetActiveProfileIdAsync(Guid userId, CancellationToken cancellationToken)
        {
            var token = tokenResolver.ResolveToken();
            if (string.IsNullOrWhiteSpace(token))
            {
                return null;
            }

            var tokenHash = DeviceSessionTokens.HashToken(token);
            if (string.IsNullOrWhiteSpace(tokenHash))
            {
                return null;
            }

            return await db.DeviceSessions
                .Where(session =>
                    session.UserId == userId
                    && session.TokenHash == tokenHash
                    && session.RevokedOnUtc == null)
                .Select(session => session.ActiveProfileId)
                .SingleOrDefaultAsync(cancellationToken);
        }
    }
}
