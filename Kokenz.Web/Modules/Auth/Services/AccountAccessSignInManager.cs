using Kokenz.Web.Modules.Auth.Data;
using Kokenz.Web.Shared.Auth.Signup;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Kokenz.Web.Modules.Auth.Services;

/// <summary>
/// Sign-in manager that consults account access state when determining whether a user can sign in.
/// </summary>
public sealed class AccountAccessSignInManager : SignInManager<AppUser>
{
    private readonly IModuleDbReadOnly _db;

    public AccountAccessSignInManager(
        UserManager<AppUser> userManager,
        IHttpContextAccessor contextAccessor,
        IUserClaimsPrincipalFactory<AppUser> claimsFactory,
        IOptions<IdentityOptions> optionsAccessor,
        ILoggerFactory loggerFactory,
        IAuthenticationSchemeProvider schemes,
        IUserConfirmation<AppUser> confirmation,
        IModuleDbReadOnly db)
        : base(
            userManager,
            contextAccessor,
            claimsFactory,
            optionsAccessor,
            loggerFactory.CreateLogger<SignInManager<AppUser>>(),
            schemes,
            confirmation)
    {
        _db = db;
    }

    /// <summary>
    /// Extends the default identity checks with account access rules.
    /// </summary>
    public override async Task<bool> CanSignInAsync(AppUser user)
    {
        if (!await base.CanSignInAsync(user))
        {
            return false;
        }

        var access = await _db.AccountAccesses
            .AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.UserId == user.Id);

        if (access is null)
        {
            return true;
        }

        return access.Status is AccountAccessStatus.Active
            or AccountAccessStatus.Pending
            or AccountAccessStatus.Suspended;
    }
}
