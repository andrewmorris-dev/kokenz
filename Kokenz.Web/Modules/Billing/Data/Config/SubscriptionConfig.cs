using Kokenz.Web.Modules.Billing.Domain.Model;
using Kokenz.Web.Platform.Core.Data.Configs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kokenz.Web.Modules.Billing.Data.Config;

/// <summary>
/// EF Core configuration for the <see cref="Subscription"/> entity.
/// </summary>
public sealed class SubscriptionConfig() : EntityConfig<Subscription>(nameof(IModuleDb.Subscriptions), IModuleDb.SchemaName)
{
    public override void Configure(EntityTypeBuilder<Subscription> builder)
    {
        base.Configure(builder);

        builder.HasKey(subscription => subscription.Id);

        builder.Property(subscription => subscription.UserId)
            .IsRequired();

        builder.Property(subscription => subscription.PlanId)
            .IsRequired();

        builder.Property(subscription => subscription.Provider)
            .IsRequired();

        builder.Property(subscription => subscription.ProviderSubscriptionId)
            .HasMaxLength(Subscription.Rules.ProviderIdMaxLength)
            .IsRequired();

        builder.Property(subscription => subscription.Status)
            .IsRequired();

        builder.Property(subscription => subscription.CurrentPeriodStartsOn)
            .IsRequired();

        builder.Property(subscription => subscription.CurrentPeriodEndsOn)
            .IsRequired();

        builder.Property(subscription => subscription.CanceledOn);

        builder.HasIndex(subscription => subscription.UserId);
        builder.HasIndex(subscription => new { subscription.Provider, subscription.ProviderSubscriptionId })
            .IsUnique();
    }
}
