using Kokenz.Web.Modules.Billing.Domain.Model;
using Kokenz.Web.Platform.Core.Data.Configs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NpgsqlTypes;

namespace Kokenz.Web.Modules.Billing.Data.Config;

/// <summary>
/// EF Core configuration for the <see cref="PlanPrice"/> entity.
/// </summary>
public sealed class PlanPriceConfig() : EntityConfig<PlanPrice>(nameof(IModuleDb.PlanPrices), IModuleDb.SchemaName)
{
    public override void Configure(EntityTypeBuilder<PlanPrice> builder)
    {
        base.Configure(builder);

        builder.HasKey(price => price.Id);

        builder.Property(price => price.RowVersion)
            .IsConcurrencyToken()
            .ValueGeneratedNever();

        builder.Property(price => price.PlanId)
            .IsRequired();

        builder.Property(price => price.Interval)
            .IsRequired();

        builder.Property(price => price.Channel)
            .IsRequired();

        builder.Property(price => price.Currency)
            .HasMaxLength(PlanPrice.Rules.CurrencyLength)
            .IsRequired();

        builder.Property(price => price.AmountCents)
            .IsRequired();

        builder.Property(price => price.Provider)
            .IsRequired();

        builder.Property(price => price.ProviderProductId)
            .HasMaxLength(PlanPrice.Rules.ProviderIdMaxLength);

        builder.Property(price => price.ProviderPriceId)
            .HasMaxLength(PlanPrice.Rules.ProviderIdMaxLength);

        builder.Property(price => price.StartsOn);
        builder.Property(price => price.EndsOn);

        builder.Property<NpgsqlRange<DateTimeOffset>>("OfferWindow")
            .HasColumnType("tstzrange")
            .HasComputedColumnSql("tstzrange(\"StartsOn\", \"EndsOn\", '[)')", stored: true);

        builder.HasIndex(price => new { price.PlanId, price.Channel, price.Interval, price.Provider });

        builder.HasIndex(price => price.PlanId);
    }
}
