using Kokenz.Web.Modules.Auth.Data;
using Kokenz.Web.Modules.Auth.Services;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Kokenz.Web.Platform.Core.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Auth.App.Profiles;

internal class GetProfiles : Kokenz.Web.Shared.Auth.Profiles.GetProfiles
{
    public sealed class Endpoint : IEndpointRegistrar
    {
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

    internal sealed class Handler(
        IModuleDbReadOnly db,
        IDeviceSessionTokenResolver tokenResolver,
        IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Response>
    {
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
