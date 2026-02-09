using Kokenz.Web.Modules.Billing.Domain.Model;
using Kokenz.Web.Platform.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Billing.Data;

/// <summary>
/// Billing module database contract for read-write operations.
/// </summary>
public interface IModuleDb : IKokenzDb
{
    /// <summary>
    /// Database schema name used by the Billing module.
    /// </summary>
    static string SchemaName => nameof(Billing).ToLowerInvariant();

    /// <summary>
    /// Billing plans.
    /// </summary>
    DbSet<Plan> Plans { get; }
    /// <summary>
    /// Prices/offers for plans.
    /// </summary>
    DbSet<PlanPrice> PlanPrices { get; }
    /// <summary>
    /// Promotions shown alongside plan pricing.
    /// </summary>
    DbSet<Promotion> Promotions { get; }
    /// <summary>
    /// User subscriptions for subscription plans.
    /// </summary>
    DbSet<Subscription> Subscriptions { get; }
    /// <summary>
    /// One-time purchases.
    /// </summary>
    DbSet<Purchase> Purchases { get; }
    /// <summary>
    /// Effective entitlements granting access to users.
    /// </summary>
    DbSet<Entitlement> Entitlements { get; }
    /// <summary>
    /// Payment-provider customer mappings per user.
    /// </summary>
    DbSet<ProviderCustomer> ProviderCustomers { get; }
    /// <summary>
    /// Stored provider webhook events for idempotent processing.
    /// </summary>
    DbSet<ProviderEvent> ProviderEvents { get; }
}
