using Kokenz.Web.Modules.Billing.Domain.Model;
using Kokenz.Web.Modules.Billing.Options;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using Stripe;

namespace Kokenz.Web.Modules.Billing.Health;

/// <summary>
/// Health check for Stripe readiness.
/// </summary>
public sealed class StripeHealthCheck(
    IConfiguration configuration,
    IOptions<StripeWebhookOptions> stripeOptionsAccessor,
    IOptions<StripeHealthOptions> healthOptionsAccessor) : IHealthCheck
{
    private readonly StripeWebhookOptions _stripeOptions = stripeOptionsAccessor?.Value ?? new StripeWebhookOptions();
    private readonly StripeHealthOptions _healthOptions = healthOptionsAccessor?.Value ?? new StripeHealthOptions();
    private readonly SemaphoreSlim _gate = new(1, 1);
    private DateTimeOffset _nextRefresh = DateTimeOffset.MinValue;
    private HealthCheckResult? _cachedResult;

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        if (!_healthOptions.Enabled)
        {
            return HealthCheckResult.Healthy("Stripe health check is disabled.");
        }

        if (!IsStripeEnabled())
        {
            return HealthCheckResult.Healthy("Stripe is not configured as the web payment provider.");
        }

        if (string.IsNullOrWhiteSpace(_stripeOptions.SecretKey))
        {
            return HealthCheckResult.Unhealthy("Billing:Stripe:SecretKey is not configured.");
        }

        if (_healthOptions.Mode == StripeHealthMode.ConfigOnly)
        {
            return HealthCheckResult.Healthy("Stripe configuration is present.");
        }

        return await CheckStripeAsync(cancellationToken).ConfigureAwait(false);
    }

    private bool IsStripeEnabled()
    {
        var configured = configuration["Billing:Payments:WebProvider"];
        if (string.IsNullOrWhiteSpace(configured))
        {
            return true;
        }

        return Enum.TryParse(configured, true, out PaymentProvider provider) && provider == PaymentProvider.Stripe;
    }

    private async Task<HealthCheckResult> CheckStripeAsync(CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        if (_cachedResult is { } cached && now < _nextRefresh)
        {
            return cached;
        }

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            now = DateTimeOffset.UtcNow;
            if (_cachedResult is { } cachedAgain && now < _nextRefresh)
            {
                return cachedAgain;
            }

            var client = new StripeClient(_stripeOptions.SecretKey);
            var balanceService = new BalanceService(client);
            await balanceService.GetAsync().ConfigureAwait(false);

            var result = HealthCheckResult.Healthy("Stripe ping succeeded.");
            _cachedResult = result;
            return result;
        }
        catch (Exception ex) when (ex is StripeException or HttpRequestException or TaskCanceledException)
        {
            var result = HealthCheckResult.Degraded("Stripe ping failed.", exception: ex);
            _cachedResult = result;
            return result;
        }
        finally
        {
            var cacheSeconds = Math.Max(1, _healthOptions.CacheSeconds);
            _nextRefresh = DateTimeOffset.UtcNow.AddSeconds(cacheSeconds);
            _gate.Release();
        }
    }
}
