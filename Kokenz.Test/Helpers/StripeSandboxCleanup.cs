using Kokenz.Web.Modules.Billing.Options;
using Microsoft.Extensions.Configuration;
using Stripe;

namespace Kokenz.Test.Helpers;

public sealed class StripeSandboxCleanup : IAsyncDisposable
{
    private readonly StripeClient _client;
    private readonly bool _cleanupEnabled;
    private readonly HashSet<string> _priceIds = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _productIds = new(StringComparer.OrdinalIgnoreCase);

    public StripeSandboxCleanup(IConfiguration configuration)
    {
        var options = configuration.GetSection(StripeWebhookOptions.SectionName).Get<StripeWebhookOptions>()
            ?? new StripeWebhookOptions();

        if (string.IsNullOrWhiteSpace(options.SecretKey))
        {
            throw new InvalidOperationException("Billing:Stripe:SecretKey is not configured.");
        }

        _client = new StripeClient(options.SecretKey);
        _cleanupEnabled = ResolveCleanupEnabled(configuration);
    }

    public bool CleanupEnabled => _cleanupEnabled;

    public void Track(string? productId, string? priceId)
    {
        if (!string.IsNullOrWhiteSpace(productId))
        {
            _productIds.Add(productId);
        }

        if (!string.IsNullOrWhiteSpace(priceId))
        {
            _priceIds.Add(priceId);
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (!_cleanupEnabled)
        {
            return;
        }

        if (_priceIds.Count > 0)
        {
            var priceService = new PriceService(_client);
            foreach (var priceId in _priceIds)
            {
                try
                {
                    await priceService.UpdateAsync(priceId, new PriceUpdateOptions
                    {
                        Active = false
                    });
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Stripe cleanup: failed to deactivate price {priceId}: {ex.Message}");
                }
            }
        }

        if (_productIds.Count > 0)
        {
            var productService = new ProductService(_client);
            foreach (var productId in _productIds)
            {
                try
                {
                    await productService.UpdateAsync(productId, new ProductUpdateOptions
                    {
                        Active = false
                    });
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Stripe cleanup: failed to deactivate product {productId}: {ex.Message}");
                }
            }
        }
    }

    private static bool ResolveCleanupEnabled(IConfiguration configuration)
    {
        var configValue = configuration["Billing:Stripe:TestCleanup"];
        if (bool.TryParse(configValue, out var parsed))
        {
            return parsed;
        }

        var envValue = Environment.GetEnvironmentVariable("STRIPE_TEST_CLEANUP");
        if (bool.TryParse(envValue, out parsed))
        {
            return parsed;
        }

        var ciValue = Environment.GetEnvironmentVariable("CI");
        if (bool.TryParse(ciValue, out parsed))
        {
            return parsed;
        }

        return false;
    }
}
