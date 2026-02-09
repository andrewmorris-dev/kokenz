using BillingPlan = Kokenz.Web.Modules.Billing.Domain.Model.Plan;
using Kokenz.Web.Modules.Billing.Domain.Model;
using Kokenz.Web.Modules.Billing.Options;
using Kokenz.Web.Platform.Core.Outbox;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Hosting;
using Stripe;
using System.Globalization;

namespace Kokenz.Web.Modules.Billing.Services.Providers.Stripe;

/// <summary>
/// Represents Stripe catalog identifiers associated with a plan price.
/// </summary>
/// <param name="ProductId">The Stripe product id.</param>
/// <param name="PriceId">The Stripe price id.</param>
public sealed record StripeCatalogPriceIds(string ProductId, string PriceId);

/// <summary>
/// Synchronizes billing plans and prices to Stripe Products and Prices.
/// </summary>
/// <remarks>
/// This service is used by outbox-driven integrations to keep Stripe's catalog aligned with the local billing
/// catalog. In non-production environments, missing Stripe credentials will cause operations to be skipped with a
/// warning. In production, missing credentials are treated as a non-retryable misconfiguration for outbox handlers.
/// </remarks>
public sealed class StripeCatalogService
{
    private readonly StripeWebhookOptions _options;
    private readonly ILogger<StripeCatalogService> _logger;
    private readonly IHostEnvironment _environment;

    public StripeCatalogService(
        IOptions<StripeWebhookOptions> options,
        ILogger<StripeCatalogService> logger,
        IHostEnvironment environment)
    {
        _options = options.Value ?? new StripeWebhookOptions();
        _logger = logger;
        _environment = environment;
    }

    /// <summary>
    /// Ensures a Stripe Price exists for the given <paramref name="plan"/> and <paramref name="price"/>, returning the
    /// Stripe product/price ids when successful.
    /// </summary>
    /// <remarks>
    /// The service can optionally reuse existing Stripe prices matched via lookup keys and metadata. When configured,
    /// it may reactivate an inactive matching Stripe price instead of creating a new one.
    /// </remarks>
    public async Task<StripeCatalogPriceIds?> EnsurePriceAsync(
        BillingPlan plan,
        PlanPrice price,
        string? providerProductId,
        CancellationToken cancellationToken)
    {
        if (!TryCreateClient(out var client))
        {
            LogMissingKey();
            return null;
        }

        if (!string.IsNullOrWhiteSpace(price.ProviderPriceId))
        {
            var resolvedProductId = string.IsNullOrWhiteSpace(providerProductId)
                ? await ResolveProductIdFromPriceAsync(price.ProviderPriceId, cancellationToken)
                : providerProductId;
            return new StripeCatalogPriceIds(resolvedProductId ?? string.Empty, price.ProviderPriceId);
        }

        var lookupKey = BuildPriceLookupKey(plan, price);
        bool? activeFilter = _options.ReuseInactivePrices ? null : true;
        var existingPrices = await FindExistingPricesAsync(client, lookupKey, price, activeFilter, cancellationToken);

        if (_options.ReuseInactivePrices && existingPrices.Count == 0)
        {
            existingPrices = await FindExistingPricesAsync(client, lookupKey, price, activeFilter: false, cancellationToken);
        }

        if (existingPrices.Count > 0)
        {
            var activeMatch = existingPrices.FirstOrDefault(candidate => candidate.Active);
            if (activeMatch is not null)
            {
                await SyncCatalogMetadataAsync(client, plan, price, activeMatch, reactivate: false, cancellationToken);
                return new StripeCatalogPriceIds(activeMatch.ProductId, activeMatch.Id);
            }

            if (_options.ReuseInactivePrices)
            {
                var inactiveMatch = existingPrices.FirstOrDefault(candidate => !candidate.Active);
                if (inactiveMatch is not null)
                {
                    await SyncCatalogMetadataAsync(client, plan, price, inactiveMatch, reactivate: true, cancellationToken);
                    return new StripeCatalogPriceIds(inactiveMatch.ProductId, inactiveMatch.Id);
                }
            }
        }

        var productId = providerProductId;
        if (string.IsNullOrWhiteSpace(productId))
        {
            var product = await CreateProductAsync(client, plan, cancellationToken);
            productId = product.Id;
        }

        var stripePrice = await CreatePriceAsync(client, plan, price, productId, cancellationToken);
        return new StripeCatalogPriceIds(productId, stripePrice.Id);
    }

    /// <summary>
    /// Resolves the Stripe product id for an existing Stripe price id.
    /// </summary>
    public async Task<string?> ResolveProductIdFromPriceAsync(string providerPriceId, CancellationToken cancellationToken)
    {
        if (!TryCreateClient(out var client))
        {
            LogMissingKey();
            return null;
        }

        var priceService = new PriceService(client);
        var stripePrice = await priceService.GetAsync(providerPriceId, null, null, cancellationToken);
        return stripePrice.ProductId;
    }

    /// <summary>
    /// Sets the active state of a Stripe price.
    /// </summary>
    /// <remarks>
    /// Uses an idempotency key derived from the operation and <paramref name="occurredOn"/> to make repeated calls safe.
    /// </remarks>
    public async Task SetPriceActiveAsync(
        string providerPriceId,
        bool isActive,
        DateTimeOffset occurredOn,
        CancellationToken cancellationToken)
    {
        if (!TryCreateClient(out var client))
        {
            LogMissingKey();
            return;
        }

        var priceService = new PriceService(client);
        var options = new PriceUpdateOptions
        {
            Active = isActive
        };

        var idempotencyKey = string.Join(
            ":",
            "kokenz",
            "stripe",
            "price",
            providerPriceId,
            "active",
            isActive ? "true" : "false",
            occurredOn.ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture));

        await priceService.UpdateAsync(
            providerPriceId,
            options,
            BuildRequestOptions(idempotencyKey),
            cancellationToken);
    }

    private async Task<Product> CreateProductAsync(StripeClient client, BillingPlan plan, CancellationToken cancellationToken)
    {
        var productService = new ProductService(client);
        var options = new ProductCreateOptions
        {
            Name = plan.DisplayName,
            Metadata = BuildPlanMetadata(plan)
        };

        return await productService.CreateAsync(
            options,
            BuildRequestOptions($"kokenz:stripe:product:{plan.Id:N}"),
            cancellationToken);
    }

    private async Task<Price> CreatePriceAsync(
        StripeClient client,
        BillingPlan plan,
        PlanPrice price,
        string productId,
        CancellationToken cancellationToken)
    {
        var priceService = new PriceService(client);
        var options = new PriceCreateOptions
        {
            Product = productId,
            Currency = price.Currency.ToLowerInvariant(),
            UnitAmount = price.AmountCents,
            Active = price.InactivatedOn is null,
            LookupKey = BuildPriceLookupKey(plan, price),
            Metadata = BuildPlanPriceMetadata(plan, price),
            Nickname = BuildPriceNickname(price.Interval)
        };

        var recurring = BuildRecurringOptions(price.Interval);
        if (recurring is not null)
        {
            options.Recurring = recurring;
        }

        return await priceService.CreateAsync(
            options,
            BuildRequestOptions($"kokenz:stripe:price:{price.Id:N}"),
            cancellationToken);
    }

    private static PriceRecurringOptions? BuildRecurringOptions(PlanInterval interval)
    {
        return interval switch
        {
            PlanInterval.Monthly => new PriceRecurringOptions { Interval = "month", IntervalCount = 1 },
            PlanInterval.Annual => new PriceRecurringOptions { Interval = "year", IntervalCount = 1 },
            _ => null
        };
    }

    private static string? BuildPriceNickname(PlanInterval interval)
    {
        return interval switch
        {
            PlanInterval.Monthly => "Monthly",
            PlanInterval.Annual => "Annual",
            PlanInterval.OneTime => "One-time",
            PlanInterval.Free => "Free",
            _ => null
        };
    }

    private string BuildPriceLookupKey(BillingPlan plan, PlanPrice price)
    {
        var prefix = _options.LookupKeyPrefix?.Trim();
        if (!string.IsNullOrEmpty(prefix))
        {
            prefix = prefix.TrimEnd(':');
        }
        else
        {
            prefix = "kokenz";
        }

        var interval = price.Interval.ToString().ToLowerInvariant();
        var planKey = plan.Key.Trim().ToLowerInvariant();
        var parts = new List<string>
        {
            prefix,
            planKey,
            interval
        };

        if (_options.LookupKeyIncludeCurrency)
        {
            parts.Add(price.Currency.ToLowerInvariant());
        }

        if (_options.LookupKeyIncludeAmount)
        {
            parts.Add(price.AmountCents.ToString(CultureInfo.InvariantCulture));
        }

        return string.Join(":", parts);
    }

    private static async Task<List<Price>> FindExistingPricesAsync(
        StripeClient client,
        string lookupKey,
        PlanPrice price,
        bool? activeFilter,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(lookupKey))
        {
            return [];
        }

        var priceService = new PriceService(client);
        var list = await priceService.ListAsync(new PriceListOptions
        {
            LookupKeys = new List<string> { lookupKey },
            Active = activeFilter,
            Limit = 100
        }, null, cancellationToken);

        return list.Data
            .Where(candidate => MatchesStripePrice(candidate, price))
            .ToList();
    }

    private async Task SyncCatalogMetadataAsync(
        StripeClient client,
        BillingPlan plan,
        PlanPrice price,
        Price stripePrice,
        bool reactivate,
        CancellationToken cancellationToken)
    {
        var productService = new ProductService(client);
        var productOptions = new ProductUpdateOptions
        {
            Name = plan.DisplayName,
            Metadata = BuildPlanMetadata(plan)
        };

        if (reactivate)
        {
            productOptions.Active = true;
        }

        await productService.UpdateAsync(
            stripePrice.ProductId,
            productOptions,
            BuildRequestOptions($"kokenz:stripe:product:{stripePrice.ProductId}:sync:{plan.Id:N}"),
            cancellationToken);

        var priceService = new PriceService(client);
        var priceOptions = new PriceUpdateOptions
        {
            Metadata = BuildPlanPriceMetadata(plan, price),
            Nickname = BuildPriceNickname(price.Interval)
        };

        if (reactivate && price.InactivatedOn is null)
        {
            priceOptions.Active = true;
        }

        await priceService.UpdateAsync(
            stripePrice.Id,
            priceOptions,
            BuildRequestOptions($"kokenz:stripe:price:{stripePrice.Id}:sync:{price.Id:N}"),
            cancellationToken);
    }

    private static bool MatchesStripePrice(Price stripePrice, PlanPrice price)
    {
        if (!string.Equals(stripePrice.Currency, price.Currency, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (stripePrice.UnitAmount != price.AmountCents)
        {
            return false;
        }

        return price.Interval switch
        {
            PlanInterval.Monthly => string.Equals(stripePrice.Recurring?.Interval, "month", StringComparison.OrdinalIgnoreCase),
            PlanInterval.Annual => string.Equals(stripePrice.Recurring?.Interval, "year", StringComparison.OrdinalIgnoreCase),
            PlanInterval.OneTime => stripePrice.Recurring is null,
            _ => true
        };
    }

    private static Dictionary<string, string> BuildPlanMetadata(BillingPlan plan) =>
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["plan_id"] = plan.Id.ToString("N"),
            ["plan_key"] = plan.Key
        };

    private static Dictionary<string, string> BuildPlanPriceMetadata(BillingPlan plan, PlanPrice price) =>
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["plan_id"] = plan.Id.ToString("N"),
            ["plan_key"] = plan.Key,
            ["plan_price_id"] = price.Id.ToString("N"),
            ["plan_interval"] = price.Interval.ToString().ToLowerInvariant(),
            ["plan_channel"] = price.Channel.ToString().ToLowerInvariant()
        };

    private bool TryCreateClient(out StripeClient client)
    {
        client = null!;
        if (string.IsNullOrWhiteSpace(_options.SecretKey))
        {
            if (_environment.IsProduction())
            {
                throw new OutboxNonRetryableException("Stripe catalog sync requires Billing:Stripe:SecretKey.");
            }

            return false;
        }

        client = new StripeClient(_options.SecretKey);
        return true;
    }

    private void LogMissingKey()
    {
        if (_logger.IsEnabled(LogLevel.Warning))
        {
            _logger.LogWarning("Stripe catalog sync skipped because Billing:Stripe:SecretKey is not configured.");
        }
    }

    private static RequestOptions BuildRequestOptions(string idempotencyKey) =>
        new()
        {
            IdempotencyKey = idempotencyKey
        };
}
