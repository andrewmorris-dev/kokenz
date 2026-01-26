using Kokenz.Web.Modules.Billing.Domain.Model;
using Kokenz.Web.Platform.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Billing.Data;

public interface IModuleDb : IKokenzDb
{
    static string SchemaName => nameof(Billing).ToLowerInvariant();

    DbSet<Plan> Plans { get; }
    DbSet<PlanPrice> PlanPrices { get; }
    DbSet<Promotion> Promotions { get; }
    DbSet<Subscription> Subscriptions { get; }
    DbSet<Purchase> Purchases { get; }
    DbSet<Entitlement> Entitlements { get; }
    DbSet<ProviderCustomer> ProviderCustomers { get; }
    DbSet<ProviderEvent> ProviderEvents { get; }
}
