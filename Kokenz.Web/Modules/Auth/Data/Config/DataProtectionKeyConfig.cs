using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kokenz.Web.Modules.Auth.Data.Config;

/// <summary>
/// EF Core configuration for ASP.NET Core data protection keys stored in the Auth schema.
/// </summary>
public class DataProtectionKeyConfig : IEntityTypeConfiguration<DataProtectionKey>
{
    public void Configure(EntityTypeBuilder<DataProtectionKey> builder)
    {
        builder.ToTable("DataProtectionKeys", IModuleDb.SchemaName);
    }
}
