using Kokenz.Web.Modules.Billing.Domain.Model;
using Kokenz.Web.Platform.Core.Data.Configs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kokenz.Web.Modules.Billing.Data.Config;

/// <summary>
/// EF Core configuration for the <see cref="Promotion"/> entity.
/// </summary>
public sealed class PromotionConfig() : EntityConfig<Promotion>(nameof(IModuleDb.Promotions), IModuleDb.SchemaName)
{
    public override void Configure(EntityTypeBuilder<Promotion> builder)
    {
        base.Configure(builder);

        builder.HasKey(promotion => promotion.Id);

        builder.Property(promotion => promotion.RowVersion)
            .IsConcurrencyToken()
            .ValueGeneratedNever();

        builder.Property(promotion => promotion.PlanId)
            .IsRequired();

        builder.Property(promotion => promotion.Channel)
            .IsRequired();

        builder.Property(promotion => promotion.Label)
            .HasMaxLength(Promotion.Rules.LabelMaxLength)
            .IsRequired();

        builder.Property(promotion => promotion.Note)
            .HasMaxLength(Promotion.Rules.NoteMaxLength)
            .IsRequired();

        builder.Property(promotion => promotion.StartsOn);
        builder.Property(promotion => promotion.EndsOn);

        builder.HasIndex(promotion => new { promotion.PlanId, promotion.Channel });
    }
}
