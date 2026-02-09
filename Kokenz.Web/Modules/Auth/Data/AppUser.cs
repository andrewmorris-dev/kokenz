using Microsoft.AspNetCore.Identity;

namespace Kokenz.Web.Modules.Auth.Data;

/// <summary>
/// Application user entity backed by ASP.NET Core Identity.
/// </summary>
public class AppUser : IdentityUser<Guid>
{
    /// <summary>
    /// Optional human-friendly display name shown in the UI.
    /// </summary>
    public string? DisplayName { get; set; }
}
