using Microsoft.AspNetCore.Identity;

namespace Kokenz.Web.Modules.Auth.Data;

public class AppUser : IdentityUser<Guid>
{
    public string? DisplayName { get; set; }
}
