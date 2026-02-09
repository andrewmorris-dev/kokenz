using Kokenz.Web.Modules.Billing.Data;
using Kokenz.Web.Modules.Billing.Domain.Model;
using Kokenz.Web.Modules.Billing.Services.Providers.Stripe;
using Kokenz.Web.Modules.Billing.Options;
using Kokenz.Web.Platform.Core.Eventing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SharedPlanPriceActivated = Kokenz.Web.Shared.Billing.Prices.Events.PlanPriceActivated;

namespace Kokenz.Web.Modules.Billing.App.Prices.Integrations;

/// <summary>
/// Stripe integration handler that activates the corresponding Stripe price when a local plan price is activated.
/// </summary>
/// <remarks>
/// This handler is gated by <see cref="StripeWebhookOptions.SyncPriceActiveState"/> and only applies to Stripe/web
/// prices that already have a provider price id stored locally.
/// </remarks>
public sealed class StripePlanPriceActivatedHandler(
    IModuleDb db,
    StripeCatalogService catalog,
    IOptions<StripeWebhookOptions> optionsAccessor,
    ILogger<StripePlanPriceActivatedHandler> logger) : IEventHandler<SharedPlanPriceActivated>
{
    private readonly StripeWebhookOptions _options = optionsAccessor?.Value ?? new StripeWebhookOptions();

    /// <summary>
    /// Sets the remote Stripe price to active when configuration allows it.
    /// </summary>
    public async Task Handle(SharedPlanPriceActivated @event, CancellationToken cancellationToken)
    {
        var price = await db.PlanPrices
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(candidate => candidate.Id == @event.PlanPriceId, cancellationToken);

        if (price is null)
        {
            if (logger.IsEnabled(LogLevel.Debug))
            {
                logger.LogDebug("Plan price {PlanPriceId} not found while activating Stripe price.", @event.PlanPriceId);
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

        if (string.IsNullOrWhiteSpace(price.ProviderPriceId))
        {
            return;
        }

        if (!_options.SyncPriceActiveState)
        {
            return;
        }

        await catalog.SetPriceActiveAsync(price.ProviderPriceId, true, @event.OccurredOn, cancellationToken);
    }
}
