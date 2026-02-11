using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;
using Kokenz.Test.Helpers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using System.Net.Http;
using Xunit;

namespace Kokenz.Test.E2E.Infrastructure;

public sealed class PlaywrightAppFixture : IAsyncLifetime
{
    private const string StripeWebhookSecretConfigKey = "Billing:Stripe:WebhookSecret";
    private const string StripeWebhookSecretValue = "whsec_test";
    private const string StripeUseTestStubConfigKey = "Billing:Stripe:UseTestStub";
    private const string StripeUseTestStubValue = "true";
    private const string FamilyMonthlyPriceConfigKey = "Billing:Seed:ProviderPriceIds:web:family:monthly";
    private const string FamilyMonthlyPriceValue = "price_test_family_monthly";
    private DistributedApplication? _app;
    private EnvironmentOverrideScope? _environmentScope;

    public Uri BaseUri { get; private set; } = default!;

    public async Task InitializeAsync()
    {
        var externalBaseUrl = Environment.GetEnvironmentVariable("KOKENZ_E2E_BASE_URL");
        if (!string.IsNullOrWhiteSpace(externalBaseUrl))
        {
            BaseUri = new Uri(externalBaseUrl.Trim().TrimEnd('/'), UriKind.Absolute);
            await WaitForHttpReadyAsync(BaseUri, TimeSpan.FromMinutes(2), TimeSpan.FromSeconds(1));
            return;
        }

        _environmentScope = EnvironmentOverrideScope.Acquire(new Dictionary<string, string?>
        {
            ["AppHost__EnableMaui"] = "false",
            ["DevTunnels__KokenzWebTunnelId"] = string.Empty
        });
        var builder = await DistributedApplicationTestingBuilder.CreateAsync<Projects.Kokenz_AppHost>(
            Array.Empty<string>(),
            configureBuilder: (appOptions, hostSettings) =>
            {
                appOptions.DisableDashboard = true;

                hostSettings ??= new HostApplicationBuilderSettings();
                hostSettings.Configuration ??= new ConfigurationManager();
                hostSettings.EnvironmentName = Environments.Development;
                hostSettings.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["AppHost:EnableMaui"] = "false",
                    ["DevTunnels:KokenzWebTunnelId"] = string.Empty,
                    [StripeWebhookSecretConfigKey] = StripeWebhookSecretValue,
                    [StripeUseTestStubConfigKey] = StripeUseTestStubValue,
                    [FamilyMonthlyPriceConfigKey] = FamilyMonthlyPriceValue,
                    ["Messaging:Email:DeliveryEnabled"] = "false"
                });
            });

        _app = await builder.BuildAsync();

        using var cts = new CancellationTokenSource(TimeSpan.FromMinutes(3));
        await _app.StartAsync(cts.Token);

        await WaitForResourceHealthyAsync(_app, builder.Resources, "kokenz-web", TimeSpan.FromMinutes(2));

        var endpoint = _app.GetEndpointForNetwork(
            "kokenz-web",
            KnownNetworkIdentifiers.LocalhostNetwork,
            "https");
        BaseUri = new UriBuilder(endpoint)
        {
            Host = "localhost"
        }.Uri;

        await WaitForHttpReadyAsync(BaseUri, TimeSpan.FromMinutes(2), TimeSpan.FromSeconds(1));
    }

    public async Task DisposeAsync()
    {
        if (_app is not null)
        {
            await _app.DisposeAsync();
        }
        _environmentScope?.Dispose();
    }

    private static async Task WaitForResourceHealthyAsync(
        DistributedApplication app,
        IEnumerable<IResource> resources,
        string resourceName,
        TimeSpan timeout)
    {
        var resource = resources.FirstOrDefault(r =>
            string.Equals(r.Name, resourceName, StringComparison.OrdinalIgnoreCase));
        if (resource is null)
        {
            return;
        }

        using var cts = new CancellationTokenSource(timeout);
        await app.ResourceNotifications.WaitForResourceHealthyAsync(resource.Name, cts.Token);
    }

    private static async Task WaitForHttpReadyAsync(Uri baseUri, TimeSpan timeout, TimeSpan pollInterval)
    {
        using var handler = new HttpClientHandler
        {
            ServerCertificateCustomValidationCallback =
                HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
        };
        using var client = new HttpClient(handler)
        {
            Timeout = TimeSpan.FromSeconds(10)
        };

        var readyUri = new Uri(baseUri, "/health");
        var start = DateTimeOffset.UtcNow;
        Exception? lastError = null;

        while (DateTimeOffset.UtcNow - start < timeout)
        {
            try
            {
                using var response = await client.GetAsync(readyUri);
                if (response.IsSuccessStatusCode)
                {
                    return;
                }
            }
            catch (Exception ex)
            {
                lastError = ex;
            }

            await Task.Delay(pollInterval);
        }

        throw new TimeoutException(
            $"Web app not ready at {readyUri}. Last error: {lastError?.Message}");
    }

}
