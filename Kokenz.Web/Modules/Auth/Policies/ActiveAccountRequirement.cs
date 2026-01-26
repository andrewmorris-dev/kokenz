using Kokenz.Web.Modules.Auth.Data;
using Kokenz.Web.Shared.Auth.Signup;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Auth.Policies;

public sealed class ActiveAccountRequirement : IAuthorizationRequirement;

public sealed class ActiveAccountAuthorizationHandler(IModuleDbReadOnly db, UserManager<AppUser> userManager)
    : AuthorizationHandler<ActiveAccountRequirement>
{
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
