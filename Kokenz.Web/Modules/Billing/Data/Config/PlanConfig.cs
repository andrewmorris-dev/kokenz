using Kokenz.Web.Modules.Billing.Domain.Model;
using Kokenz.Web.Platform.Core.Data.Configs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kokenz.Web.Modules.Billing.Data.Config;

/// <summary>
/// EF Core configuration for the <see cref="Plan"/> entity.
/// </summary>
public sealed class PlanConfig() : EntityConfig<Plan>(nameof(IModuleDb.Plans), IModuleDb.SchemaName)
{
    public override void Configure(EntityTypeBuilder<Plan> builder)
    {
        base.Configure(builder);

        builder.HasKey(plan => plan.Id);

        builder.Property(plan => plan.RowVersion)
            .IsConcurrencyToken()
            .ValueGeneratedNever();

        builder.Property(plan => plan.Key)
            .HasMaxLength(Plan.Rules.KeyMaxLength)
            .IsRequired();

        builder.Property(plan => plan.DisplayName)
            .HasMaxLength(Plan.Rules.DisplayNameMaxLength)
            .IsRequired();

        builder.Property(plan => plan.Type)
            .IsRequired();

        builder.Property(plan => plan.TrialDays)
            .IsRequired();

        builder.Property(plan => plan.IsDefault)
            .IsRequired();

        builder.HasIndex(plan => plan.Key)
            .IsUnique();

        builder.HasIndex(plan => plan.IsDefault)
            .IsUnique()
            .HasFilter("\"IsDefault\" IS TRUE AND \"DeletedOn\" IS NULL AND \"InactivatedOn\" IS NULL");
    }
}
