using Kokenz.Web.Modules.Billing.Data;
using Kokenz.Web.Modules.Billing.Domain.Model;
using Kokenz.Web.Modules.Billing.Services.Providers.Stripe;
using Kokenz.Web.Platform.Core.Eventing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SharedPlanPriceCreated = Kokenz.Web.Shared.Billing.Prices.Events.PlanPriceCreated;

namespace Kokenz.Web.Modules.Billing.App.Prices.Integrations;

/// <summary>
/// Stripe integration handler that ensures newly created Stripe-backed plan prices exist in the Stripe catalog.
/// </summary>
/// <remarks>
/// Consumes the shared outbox <c>billing.plan-prices.created</c> event and performs best-effort synchronization:
/// if the local price no longer exists (or is not a Stripe/web price), the event is ignored.
/// </remarks>
public sealed class StripePlanPriceCreatedHandler(
    IModuleDb db,
    StripeCatalogService catalog,
    ILogger<StripePlanPriceCreatedHandler> logger) : IEventHandler<SharedPlanPriceCreated>
{
    /// <summary>
    /// Creates or reconciles the Stripe product/price and stores provider identifiers on the local plan price.
    /// </summary>
    public async Task Handle(SharedPlanPriceCreated @event, CancellationToken cancellationToken)
    {
        var price = await db.PlanPrices
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(candidate => candidate.Id == @event.PlanPriceId, cancellationToken);

        if (price is null)
        {
            if (logger.IsEnabled(LogLevel.Debug))
            {
                logger.LogDebug("Plan price {PlanPriceId} not found while syncing Stripe catalog.", @event.PlanPriceId);
            }
            return;
        }

        if (price.Provider != PaymentProvider.Stripe || price.Channel != PlanChannel.Web)
        {
            return;
        }

        if (price.DeletedOn is not null)
        {
            return;
        }

        if (!string.IsNullOrWhiteSpace(price.ProviderPriceId))
        {
            if (string.IsNullOrWhiteSpace(price.ProviderProductId))
            {
                var productId = await catalog.ResolveProductIdFromPriceAsync(
                    price.ProviderPriceId,
                    cancellationToken);
                if (!string.IsNullOrWhiteSpace(productId))
                {
                    price.UpdateProviderIds(productId, price.ProviderPriceId);
                    await db.SaveChangesAsync(cancellationToken);
                }
            }
            return;
        }

        var plan = await db.Plans
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(candidate => candidate.Id == price.PlanId, cancellationToken);

        if (plan is null)
        {
            if (logger.IsEnabled(LogLevel.Debug))
            {
                logger.LogDebug("Plan {PlanId} not found while syncing Stripe catalog.", price.PlanId);
            }
            return;
        }

        var providerProductId = price.ProviderProductId;
        if (string.IsNullOrWhiteSpace(providerProductId))
        {
            providerProductId = await db.PlanPrices
                .IgnoreQueryFilters()
                .Where(candidate =>
                    candidate.PlanId == plan.Id &&
                    candidate.Provider == PaymentProvider.Stripe &&
                    !string.IsNullOrEmpty(candidate.ProviderProductId))
                .Select(candidate => candidate.ProviderProductId)
                .FirstOrDefaultAsync(cancellationToken);
        }

        var created = await catalog.EnsurePriceAsync(plan, price, providerProductId, cancellationToken);
        if (created is null)
        {
            return;
        }

        price.UpdateProviderIds(created.ProductId, created.PriceId);
        await db.SaveChangesAsync(cancellationToken);
    }
}
