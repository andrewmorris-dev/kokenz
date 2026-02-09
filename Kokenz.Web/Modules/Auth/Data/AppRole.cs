using Microsoft.AspNetCore.Identity;

namespace Kokenz.Web.Modules.Auth.Data;

/// <summary>
/// Application role entity backed by ASP.NET Core Identity.
/// </summary>
public class AppRole : IdentityRole<Guid>
{
}
