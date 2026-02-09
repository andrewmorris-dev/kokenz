using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Auth.Data;

/// <summary>
/// Extension methods for configuring Auth module EF Core model mappings.
/// </summary>
public static class AuthModelBuilderExtensions
{
    /// <summary>
    /// Configures Identity tables to use the Auth schema and module-specific table names.
    /// </summary>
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
