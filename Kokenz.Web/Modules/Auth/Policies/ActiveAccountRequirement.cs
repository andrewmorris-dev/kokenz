using Kokenz.Web.Modules.Auth.Data;
using Kokenz.Web.Shared.Auth.Signup;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Auth.Policies;

/// <summary>
/// Authorization requirement that enforces the user has an active account (based on billing/entitlement state).
/// </summary>
public sealed class ActiveAccountRequirement : IAuthorizationRequirement;

/// <summary>
/// Evaluates <see cref="ActiveAccountRequirement"/> by reading the user's <see cref="AccountAccessStatus"/> record.
/// </summary>
public sealed class ActiveAccountAuthorizationHandler(IModuleDbReadOnly db, UserManager<AppUser> userManager)
    : AuthorizationHandler<ActiveAccountRequirement>
{
    /// <summary>
    /// Succeeds when the user has no access record (default allow) or when their access status is active.
    /// </summary>
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        ActiveAccountRequirement requirement)
    {
        var userId = userManager.GetUserId(context.User);
        if (!Guid.TryParse(userId, out var parsedUserId))
        {
            return;
        }

        var access = await db.AccountAccesses
            .AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.UserId == parsedUserId);

        if (access is null || access.Status == AccountAccessStatus.Active)
        {
            context.Succeed(requirement);
        }
    }
}
