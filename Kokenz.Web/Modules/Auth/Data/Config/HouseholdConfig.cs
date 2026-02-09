using Kokenz.Web.Modules.Auth.Domain.Model;
using Kokenz.Web.Platform.Core.Data.Configs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kokenz.Web.Modules.Auth.Data.Config;

/// <summary>
/// EF Core configuration for the <see cref="Household"/> entity.
/// </summary>
public sealed class HouseholdConfig() : EntityConfig<Household>(nameof(IModuleDb.Households), IModuleDb.SchemaName)
{
    public override void Configure(EntityTypeBuilder<Household> builder)
    {
        base.Configure(builder);

        builder.HasKey(household => household.Id);

        builder.Property(household => household.OwnerUserId)
            .IsRequired();

        builder.Property(household => household.Name)
            .HasMaxLength(Household.Rules.NameMaxLength)
            .IsRequired();

        builder.Property(household => household.RowVersion)
            .IsConcurrencyToken()
            .ValueGeneratedNever();

        builder.HasIndex(household => household.OwnerUserId);
    }
}
