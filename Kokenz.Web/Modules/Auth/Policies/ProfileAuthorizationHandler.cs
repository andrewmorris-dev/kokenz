using System.Security.Claims;
using Kokenz.Web.Modules.Auth.Domain.Model;
using Kokenz.Web.Platform.Core.Identity;
using Microsoft.AspNetCore.Authorization;

namespace Kokenz.Web.Modules.Auth.Policies;

/// <summary>
/// Authorization handler that validates the caller has an active profile selection for the current device session.
/// </summary>
/// <remarks>
/// Profile selection is resolved via a device session token. When a parent profile is required, the handler also
/// enforces that the parent verification window (PIN verification) is still valid.
/// </remarks>
public sealed class ProfileAuthorizationHandler(
    IDeviceSessionTokenResolver tokenResolver,
    IActiveProfileContextResolver activeProfileResolver) : AuthorizationHandler<ProfileRequirement>
{
    /// <summary>
    /// Resolves the active profile for the request and succeeds when it satisfies the requirement.
    /// </summary>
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

        if (requirement.RequiredType is ProfileType.Parent)
        {
            if (!resolved.IsParent)
            {
                return;
            }

            if (resolved.RequiresPin && (resolved.ParentVerifiedUntilUtc is not { } verifiedUntilUtc ||
                verifiedUntilUtc <= DateTimeOffset.UtcNow))
            {
                return;
            }
        }
        else if (requirement.RequiredType is ProfileType.Child)
        {
            if (resolved.IsParent)
            {
                return;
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
