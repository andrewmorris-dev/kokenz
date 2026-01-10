using Aspire.Hosting;
using Kokenz.Migrations;
using Kokenz.Web.Platform.Core.Data.Seeder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Kokenz.Test.Helpers;

public class TestFixture : IAsyncLifetime
{
    private DistributedApplication? _infraApp;
    private KokenzWebApplicationFactory? _factory;
    private string? _previousConnectionString;
    private string? _previousMediaConnectionString;

    public IServiceProvider Services => _factory?.Services
        ?? throw new InvalidOperationException("Test fixture has not been initialized.");

    public HttpClient CreateClient() => _factory?.CreateClient()
        ?? throw new InvalidOperationException("Test fixture has not been initialized.");

    protected virtual IReadOnlyCollection<Type> AdditionalSeeders => Array.Empty<Type>();

    public async Task InitializeAsync()
    {
        var distributedBuilder = await DistributedApplicationTestingBuilder.CreateAsync<Projects.Kokenz_AppHost>(
            Array.Empty<string>(),
            configureBuilder: (appOptions, hostSettings) =>
            {
                appOptions.DisableDashboard = true;

                hostSettings ??= new HostApplicationBuilderSettings();
                hostSettings.Configuration ??= new ConfigurationManager();
            });

        var projectResources = distributedBuilder.Resources.OfType<ProjectResource>().ToList();
        foreach (var project in projectResources)
        {
            distributedBuilder.Resources.Remove(project);
        }

        _infraApp = await distributedBuilder.BuildAsync();
        await StartInfraAsync(_infraApp, TimeSpan.FromMinutes(2));

        await WaitForResourceHealthyAsync(_infraApp, distributedBuilder.Resources, "postgres", TimeSpan.FromMinutes(1));
        await WaitForResourceHealthyAsync(_infraApp, distributedBuilder.Resources, "storage", TimeSpan.FromMinutes(1));

        var connectionString = await _infraApp.GetConnectionStringAsync("kokenz", CancellationToken.None)
            ?? throw new InvalidOperationException("Connection string for 'kokenz' is not available.");

        _previousConnectionString = Environment.GetEnvironmentVariable("ConnectionStrings__kokenz");
        Environment.SetEnvironmentVariable("ConnectionStrings__kokenz", connectionString);

        var mediaConnectionString = await _infraApp.GetConnectionStringAsync("media", CancellationToken.None)
            ?? throw new InvalidOperationException("Connection string for 'media' is not available.");

        _previousMediaConnectionString = Environment.GetEnvironmentVariable("ConnectionStrings__media");
        Environment.SetEnvironmentVariable("ConnectionStrings__media", mediaConnectionString);

        _factory = new KokenzWebApplicationFactory();

        _ = _factory.Services;

        var loggerFactory = _factory.Services.GetRequiredService<ILoggerFactory>();
        var logger = loggerFactory.CreateLogger("Kokenz.Migrations");
        using var cts = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        await MigrationRunner.RunAsync(_factory.Services, logger, cts.Token);

        if (AdditionalSeeders.Count > 0)
        {
            await SeedAsync(AdditionalSeeders, CancellationToken.None);
        }
    }

    public async Task DisposeAsync()
    {
        _factory?.Dispose();
        Environment.SetEnvironmentVariable("ConnectionStrings__kokenz", _previousConnectionString);
        Environment.SetEnvironmentVariable("ConnectionStrings__media", _previousMediaConnectionString);

        if (_infraApp is not null)
        {
            await _infraApp.DisposeAsync();
        }
    }

    private static async Task WaitForResourceHealthyAsync(
        DistributedApplication app,
        IEnumerable<IResource> resources,
        string resourceName,
        TimeSpan timeout)
    {
        var resource = resources.FirstOrDefault(r => string.Equals(r.Name, resourceName, StringComparison.OrdinalIgnoreCase));
        if (resource is null)
        {
            return;
        }

        using var cts = new CancellationTokenSource(timeout);
        await app.ResourceNotifications.WaitForResourceHealthyAsync(resource.Name, cts.Token);
    }

    private static async Task StartInfraAsync(DistributedApplication app, TimeSpan timeout)
    {
        using var cts = new CancellationTokenSource(timeout);
        await app.StartAsync(cts.Token);
    }

    public Task SeedAsync<TSeeder>(CancellationToken cancellationToken = default)
        where TSeeder : class, ISeeder =>
        SeedAsync([typeof(TSeeder)], cancellationToken);

    public Task SeedAsync(params Type[] seederTypes) =>
        SeedAsync(seederTypes, CancellationToken.None);

    public async Task SeedAsync(IEnumerable<Type> seederTypes, CancellationToken cancellationToken = default)
    {
        if (_factory is null)
        {
            throw new InvalidOperationException("Test fixture has not been initialized.");
        }

        var targets = seederTypes?
            .Where(type => type is not null)
            .Distinct()
            .ToList();

        if (targets is null || targets.Count == 0)
        {
            return;
        }

        foreach (var seederType in targets)
        {
            if (!typeof(ISeeder).IsAssignableFrom(seederType))
            {
                throw new ArgumentException($"Seeder type {seederType.FullName} does not implement {nameof(ISeeder)}.");
            }

            using var scope = _factory.Services.CreateScope();
            var provider = scope.ServiceProvider;
            var seeder = (ISeeder)ActivatorUtilities.CreateInstance(provider, seederType);
            await seeder.Execute(provider, cancellationToken);
        }
    }

    private sealed class KokenzWebApplicationFactory : WebApplicationFactory<Kokenz.Web.Modules.Gateway.Module>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment(Environments.Development);
        }
    }
}
