using System.Security.Claims;
using Kokenz.Web.Modules.Auth.Data;
using Kokenz.Web.Modules.Auth.Policies;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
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
                    var response = await handler.Execute<Response>(cancellationToken);
                    return Results.Ok(response);
                })
                .WithModuleName<GetProfiles>()
                .WithTags("Auth")
                .RequireAuthorization();
        }
    }

    internal sealed class Handler(
        IModuleDbReadOnly db,
        IHttpContextAccessor httpContextAccessor,
        IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Response>
    {
        public async Task<Response> Execute(CancellationToken cancellationToken)
        {
            var userId = RequireUserId();

            var profiles = await db.Profiles
                .IgnoreQueryFilters()
                .Where(profile => profile.UserId == userId && profile.DeletedOn == null)
                .OrderBy(profile => profile.Type)
                .ThenBy(profile => profile.DisplayName)
                .ToListAsync(cancellationToken);

            var now = DateTimeOffset.UtcNow;
            var activeProfileId = httpContextAccessor.HttpContext?.User is { } principal
                ? TryGetProfileId(principal)
                : null;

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

        private static Guid? TryGetProfileId(ClaimsPrincipal user)
        {
            var value = user.FindFirst(AuthClaimTypes.ProfileId)?.Value;
            return Guid.TryParse(value, out var profileId) ? profileId : null;
        }
    }
}
