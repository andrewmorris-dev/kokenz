using Kokenz.Web.Modules.Billing.Domain.Model;
using Kokenz.Web.Platform.Core.Data.Configs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kokenz.Web.Modules.Billing.Data.Config;

/// <summary>
/// EF Core configuration for the <see cref="Entitlement"/> entity.
/// </summary>
public sealed class EntitlementConfig() : EntityConfig<Entitlement>(nameof(IModuleDb.Entitlements), IModuleDb.SchemaName)
{
    public override void Configure(EntityTypeBuilder<Entitlement> builder)
    {
        base.Configure(builder);

        builder.HasKey(entitlement => entitlement.Id);

        builder.Property(entitlement => entitlement.UserId)
            .IsRequired();

        builder.Property(entitlement => entitlement.PlanId)
            .IsRequired();

        builder.Property(entitlement => entitlement.Status)
            .IsRequired();

        builder.Property(entitlement => entitlement.SourceProvider)
            .IsRequired();

        builder.Property(entitlement => entitlement.SourceId)
            .HasMaxLength(Entitlement.Rules.SourceIdMaxLength);

        builder.Property(entitlement => entitlement.EffectiveOn)
            .IsRequired();

        builder.Property(entitlement => entitlement.ExpiresOn);

        builder.Property(entitlement => entitlement.IsLifetime)
            .IsRequired();

        builder.HasIndex(entitlement => entitlement.UserId);
        builder.HasIndex(entitlement => new { entitlement.UserId, entitlement.PlanId });
    }
}
