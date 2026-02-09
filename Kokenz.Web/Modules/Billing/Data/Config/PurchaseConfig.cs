using Kokenz.Web.Modules.Billing.Domain.Model;
using Kokenz.Web.Platform.Core.Data.Configs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kokenz.Web.Modules.Billing.Data.Config;

/// <summary>
/// EF Core configuration for the <see cref="Purchase"/> entity.
/// </summary>
public sealed class PurchaseConfig() : EntityConfig<Purchase>(nameof(IModuleDb.Purchases), IModuleDb.SchemaName)
{
    public override void Configure(EntityTypeBuilder<Purchase> builder)
    {
        base.Configure(builder);

        builder.HasKey(purchase => purchase.Id);

        builder.Property(purchase => purchase.UserId)
            .IsRequired();

        builder.Property(purchase => purchase.PlanId)
            .IsRequired();

        builder.Property(purchase => purchase.Provider)
            .IsRequired();

        builder.Property(purchase => purchase.ProviderPurchaseId)
            .HasMaxLength(Purchase.Rules.ProviderIdMaxLength)
            .IsRequired();

        builder.Property(purchase => purchase.PurchasedOn)
            .IsRequired();

        builder.Property(purchase => purchase.RevokedOn);

        builder.HasIndex(purchase => purchase.UserId);
        builder.HasIndex(purchase => new { purchase.Provider, purchase.ProviderPurchaseId })
            .IsUnique();
    }
}
