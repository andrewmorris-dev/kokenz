using Kokenz.Web.Modules.Billing.Domain.Model;
using Kokenz.Web.Platform.Core.Data.Configs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kokenz.Web.Modules.Billing.Data.Config;

/// <summary>
/// EF Core configuration for the <see cref="ProviderCustomer"/> entity.
/// </summary>
public sealed class ProviderCustomerConfig() : EntityConfig<ProviderCustomer>(nameof(IModuleDb.ProviderCustomers), IModuleDb.SchemaName)
{
    public override void Configure(EntityTypeBuilder<ProviderCustomer> builder)
    {
        base.Configure(builder);

        builder.HasKey(customer => customer.Id);

        builder.Property(customer => customer.UserId)
            .IsRequired();

        builder.Property(customer => customer.Provider)
            .IsRequired();

        builder.Property(customer => customer.ProviderCustomerId)
            .HasMaxLength(ProviderCustomer.Rules.ProviderIdMaxLength)
            .IsRequired();

        builder.HasIndex(customer => customer.UserId);
        builder.HasIndex(customer => new { customer.Provider, customer.ProviderCustomerId })
            .IsUnique();
    }
}
