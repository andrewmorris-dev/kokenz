using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using System.Net.Http;
using Xunit;

namespace Kokenz.Test.E2E.Infrastructure;

public sealed class PlaywrightAppFixture : IAsyncLifetime
{
    private const string StripeWebhookSecretKey = "Billing__Stripe__WebhookSecret";
    private const string StripeWebhookSecretValue = "whsec_test";
    private const string StripeUseTestStubKey = "Billing__Stripe__UseTestStub";
    private const string StripeUseTestStubValue = "true";
    private const string FamilyMonthlyPriceKey = "Billing__Seed__ProviderPriceIds__web__family__monthly";
    private const string FamilyMonthlyPriceValue = "price_test_family_monthly";
    private DistributedApplication? _app;
    private string? _previousDotnetEnvironment;
    private string? _previousAspNetCoreEnvironment;
    private string? _previousStripeWebhookSecret;
    private string? _previousStripeUseTestStub;
    private string? _previousFamilyMonthlyPriceId;

    public Uri BaseUri { get; private set; } = default!;

    public async Task InitializeAsync()
    {
        _previousDotnetEnvironment = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT");
        _previousAspNetCoreEnvironment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
        _previousStripeWebhookSecret = Environment.GetEnvironmentVariable(StripeWebhookSecretKey);
        _previousStripeUseTestStub = Environment.GetEnvironmentVariable(StripeUseTestStubKey);
        _previousFamilyMonthlyPriceId = Environment.GetEnvironmentVariable(FamilyMonthlyPriceKey);
        Environment.SetEnvironmentVariable("DOTNET_ENVIRONMENT", Environments.Development);
        Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", Environments.Development);
        Environment.SetEnvironmentVariable(StripeWebhookSecretKey, StripeWebhookSecretValue);
        Environment.SetEnvironmentVariable(StripeUseTestStubKey, StripeUseTestStubValue);
        Environment.SetEnvironmentVariable(FamilyMonthlyPriceKey, FamilyMonthlyPriceValue);

        var builder = await DistributedApplicationTestingBuilder.CreateAsync<Projects.Kokenz_AppHost>(
            Array.Empty<string>(),
            configureBuilder: (appOptions, hostSettings) =>
            {
                appOptions.DisableDashboard = true;

                hostSettings ??= new HostApplicationBuilderSettings();
                hostSettings.Configuration ??= new ConfigurationManager();
                hostSettings.EnvironmentName = Environments.Development;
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

        Environment.SetEnvironmentVariable("DOTNET_ENVIRONMENT", _previousDotnetEnvironment);
        Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", _previousAspNetCoreEnvironment);
        Environment.SetEnvironmentVariable(StripeWebhookSecretKey, _previousStripeWebhookSecret);
        Environment.SetEnvironmentVariable(StripeUseTestStubKey, _previousStripeUseTestStub);
        Environment.SetEnvironmentVariable(FamilyMonthlyPriceKey, _previousFamilyMonthlyPriceId);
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
