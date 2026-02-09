using System.Security.Claims;
using Kokenz.Web.Modules.Auth.Domain.Model;
using Kokenz.Web.Platform.Core.Identity;
using Microsoft.AspNetCore.Authorization;

namespace Kokenz.Web.Modules.Auth.Policies;

public sealed class ProfileAuthorizationHandler(
    IDeviceSessionTokenResolver tokenResolver,
    IActiveProfileContextResolver activeProfileResolver) : AuthorizationHandler<ProfileRequirement>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, ProfileRequirement requirement)
    {
        var userId = TryGetUserId(context.User);
        if (!userId.HasValue)
        {
            return;
        }

        var token = tokenResolver.ResolveToken();
        if (string.IsNullOrWhiteSpace(token))
        {
            return;
        }

        var resolved = await activeProfileResolver.ResolveAsync(userId.Value, token, CancellationToken.None);
        if (resolved is null)
        {
            return;
        }

        if (requirement.RequiredType is ProfileType requiredType)
        {
            if (requiredType == ProfileType.Parent)
            {
                if (!resolved.IsParent)
                {
                    return;
                }

                if (resolved.ParentVerifiedUntilUtc is not { } verifiedUntilUtc ||
                    verifiedUntilUtc <= DateTimeOffset.UtcNow)
                {
                    return;
                }
            }
        }

        context.Succeed(requirement);
    }

    private static Guid? TryGetUserId(ClaimsPrincipal user)
    {
        var value = user.FindFirst("sub")?.Value
                    ?? user.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        return Guid.TryParse(value, out var parsed) ? parsed : null;
    }
}
