using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Auth.Data;

public static class   AuthModelBuilderExtensions
{
    public static void ConfigureAuthSchema(this ModelBuilder builder)
    {
        var schema = IModuleDb.SchemaName;

        builder.Entity<AppUser>().ToTable("Users", schema);
        builder.Entity<AppRole>().ToTable("Roles", schema);
        builder.Entity<IdentityUserRole<Guid>>().ToTable("UserRoles", schema);
        builder.Entity<IdentityUserClaim<Guid>>().ToTable("UserClaims", schema);
        builder.Entity<IdentityUserLogin<Guid>>().ToTable("UserLogins", schema);
        builder.Entity<IdentityRoleClaim<Guid>>().ToTable("RoleClaims", schema);
        builder.Entity<IdentityUserToken<Guid>>().ToTable("UserTokens", schema);
    }
}
