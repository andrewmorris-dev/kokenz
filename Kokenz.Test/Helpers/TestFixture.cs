using Aspire.Hosting;
using Kokenz.Web.Platform.Core.Data.Seeder;
using Kokenz.Migrations;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Authentication;
using Npgsql;
using Kokenz.Web.Modules.Gateway.Data;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Kokenz.Test.Helpers;

public class TestFixture : IAsyncLifetime
{
    private DistributedApplication? _infraApp;
    private KokenzWebApplicationFactory? _factory;
    private EnvironmentOverrideScope? _environmentScope;

    public IServiceProvider Services => _factory?.Services
        ?? throw new InvalidOperationException("Test fixture has not been initialized.");

    public HttpClient CreateClient() => _factory?.CreateClient()
        ?? throw new InvalidOperationException("Test fixture has not been initialized.");

    public HttpClient CreateClient(WebApplicationFactoryClientOptions options) => _factory?.CreateClient(options)
        ?? throw new InvalidOperationException("Test fixture has not been initialized.");

    public HttpClient CreateAdminClient()
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthHandler.RoleHeader, "admin");
        return client;
    }

    protected virtual IReadOnlyCollection<Type> AdditionalSeeders => Array.Empty<Type>();
    protected virtual IReadOnlyDictionary<string, string?> WebAppOverrides => new Dictionary<string, string?>();

    public async Task InitializeAsync()
    {
        _environmentScope = EnvironmentOverrideScope.Acquire(new Dictionary<string, string?>
        {
            ["AppHost__EnableMaui"] = "false",
            ["DevTunnels__KokenzWebTunnelId"] = string.Empty
        });
        var distributedBuilder = await DistributedApplicationTestingBuilder.CreateAsync<Projects.Kokenz_AppHost>(
            Array.Empty<string>(),
            configureBuilder: (appOptions, hostSettings) =>
            {
                appOptions.DisableDashboard = true;

                hostSettings ??= new HostApplicationBuilderSettings();
                hostSettings.Configuration ??= new ConfigurationManager();
                hostSettings.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Billing:Stripe:EnableCli"] = "false",
                    ["AppHost:EnableMaui"] = "false",
                    ["DevTunnels:KokenzWebTunnelId"] = string.Empty
                });
            });

        var projectResources = distributedBuilder.Resources.OfType<ProjectResource>().ToList();
        foreach (var project in projectResources)
        {
            distributedBuilder.Resources.Remove(project);
        }

        var stripeCliResources = distributedBuilder.Resources
            .Where(resource => string.Equals(resource.Name, "stripe-cli", StringComparison.OrdinalIgnoreCase))
            .ToList();
        foreach (var stripeCli in stripeCliResources)
        {
            distributedBuilder.Resources.Remove(stripeCli);
        }

        _infraApp = await distributedBuilder.BuildAsync();
        await StartInfraAsync(_infraApp, TimeSpan.FromMinutes(2));

        var postgresConnectionString = await _infraApp.GetConnectionStringAsync("kokenz-postgres", CancellationToken.None)
            ?? throw new InvalidOperationException("Connection string for 'kokenz-postgres' is not available.");
        var postgresPortOverride = GetPostgresPortOverride(_infraApp, "kokenz-postgres", "tcp");
        postgresConnectionString = RewriteForContainer(postgresConnectionString, postgresPortOverride);

        await EnsurePostgresDatabaseAsync(postgresConnectionString, "kokenz", TimeSpan.FromSeconds(30), CancellationToken.None);

        var connectionString = new NpgsqlConnectionStringBuilder(postgresConnectionString)
        {
            Database = "kokenz"
        }.ToString();

        await VerifyPostgresConnectionAsync(connectionString, TimeSpan.FromSeconds(30), CancellationToken.None);

        var storageConnectionString = await _infraApp.GetConnectionStringAsync("kokenz-storage", CancellationToken.None)
            ?? throw new InvalidOperationException("Connection string for 'kokenz-storage' is not available.");
        storageConnectionString = RewriteForContainer(storageConnectionString);

        var certificate = TestAuthCertificate.Create();
        var webAppOverrides = new Dictionary<string, string?>
        {
            ["ConnectionStrings:kokenz"] = connectionString,
            ["ConnectionStrings:kokenz-storage"] = storageConnectionString,
            ["Auth:Authority"] = "https://localhost",
            ["Auth:IssuerUri"] = "https://localhost",
            ["Auth:DataProtection:CertificateBase64"] = certificate.Base64,
            ["Auth:DataProtection:CertificatePassword"] = certificate.Password,
            ["DevTunnels:KokenzWebTunnelId"] = string.Empty,
            ["Authentication:Google:ClientId"] = string.Empty,
            ["Authentication:Google:ClientSecret"] = string.Empty,
            ["Messaging:Email:DeliveryEnabled"] = "false",

            // Prevent background retention from racing integration tests that acquire the advisory lock.
            ["Outbox:Retention:Enabled"] = "false"
        };

        foreach (var kvp in WebAppOverrides)
        {
            webAppOverrides[kvp.Key] = kvp.Value;
        }

        _factory = new KokenzWebApplicationFactory(webAppOverrides);

        _ = _factory.Services;

        var configuredConnectionString = _factory.Services
            .GetRequiredService<IConfiguration>()
            .GetConnectionString("kokenz");
        if (string.IsNullOrWhiteSpace(configuredConnectionString))
        {
            throw new InvalidOperationException("Configuration missing ConnectionStrings:kokenz.");
        }

        if (!string.Equals(configuredConnectionString, connectionString, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"ConnectionStrings:kokenz mismatch. Expected {FormatConnectionInfo(connectionString)}, " +
                $"found {FormatConnectionInfo(configuredConnectionString)}.");
        }

        await VerifyAppDbConnectionAsync(_factory.Services, connectionString, CancellationToken.None);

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

        if (_infraApp is not null)
        {
            await _infraApp.DisposeAsync();
        }
        _environmentScope?.Dispose();
    }

    private static async Task StartInfraAsync(DistributedApplication app, TimeSpan timeout)
    {
        using var cts = new CancellationTokenSource(timeout);
        await app.StartAsync(cts.Token);
    }

    private static async Task EnsurePostgresDatabaseAsync(
        string connectionString,
        string databaseName,
        TimeSpan timeout,
        CancellationToken cancellationToken)
    {
        var adminBuilder = new NpgsqlConnectionStringBuilder(connectionString)
        {
            Database = "postgres"
        };

        var deadline = DateTimeOffset.UtcNow.Add(timeout);
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await using var connection = new NpgsqlConnection(adminBuilder.ConnectionString);
                await connection.OpenAsync(cancellationToken);

                await using var existsCommand = new NpgsqlCommand(
                    "SELECT 1 FROM pg_database WHERE datname = @name",
                    connection);
                existsCommand.Parameters.AddWithValue("name", databaseName);
                var exists = await existsCommand.ExecuteScalarAsync(cancellationToken) is not null;

                if (!exists)
                {
                    await using var createCommand = new NpgsqlCommand(
                        $"CREATE DATABASE \"{databaseName}\"",
                        connection);
                    await createCommand.ExecuteNonQueryAsync(cancellationToken);
                }

                return;
            }
            catch (PostgresException ex) when (ex.SqlState == "42P04")
            {
                return;
            }
            catch when (DateTimeOffset.UtcNow < deadline && !cancellationToken.IsCancellationRequested)
            {
                await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken);
            }
        }

        throw new TimeoutException($"Timed out creating database '{databaseName}'.");
    }

    private static async Task VerifyPostgresConnectionAsync(
        string connectionString,
        TimeSpan timeout,
        CancellationToken cancellationToken)
    {
        var builder = new NpgsqlConnectionStringBuilder(connectionString);
        var deadline = DateTimeOffset.UtcNow.Add(timeout);
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await using var connection = new NpgsqlConnection(builder.ConnectionString);
                await connection.OpenAsync(cancellationToken);
                return;
            }
            catch (Exception ex) when (DateTimeOffset.UtcNow < deadline && !cancellationToken.IsCancellationRequested)
            {
                await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken);
                if (DateTimeOffset.UtcNow >= deadline)
                {
                    throw new InvalidOperationException(
                        $"Failed to connect to Postgres at {builder.Host}:{builder.Port}/{builder.Database} as {builder.Username}.",
                        ex);
                }
            }
        }

        throw new TimeoutException(
            $"Timed out connecting to Postgres at {builder.Host}:{builder.Port}/{builder.Database} as {builder.Username}.");
    }

    private static string FormatConnectionInfo(string connectionString)
    {
        var builder = new NpgsqlConnectionStringBuilder(connectionString);
        return $"{builder.Host}:{builder.Port}/{builder.Database} as {builder.Username}";
    }

    private static string RewriteForContainer(string connectionString, int? portOverride = null)
    {
        if (!IsRunningInContainer())
        {
            return connectionString;
        }

        var dockerHost = GetDockerHostForContainer();

        // Aspire resources are started on the host Docker daemon, while these tests run
        // inside a job container. Connection strings returned by Aspire are sometimes
        // only valid from the host's network perspective (for example: an IPv6 literal
        // that isn't routable from our IPv4-only job containers). Rewrite those hosts
        // to a stable host gateway alias so the job container can connect.
        if (TryRewriteAzureStorageConnectionStringForContainer(connectionString, dockerHost, out var storageRewritten))
        {
            return storageRewritten;
        }

        if (TryRewritePostgresConnectionStringForContainer(connectionString, dockerHost, portOverride, out var rewritten))
        {
            return rewritten;
        }

        // Fall back to simple string replacement for non-Postgres connection strings.
        return RewriteCommonLocalhosts(connectionString, dockerHost);
    }

    private static string GetDockerHostForContainer()
    {
        var dockerHost = Environment.GetEnvironmentVariable("KOKENZ_TEST_DOCKER_HOST");
        if (string.IsNullOrWhiteSpace(dockerHost))
        {
            // CI runs tests inside a job container but starts Aspire resources on the host's
            // Docker daemon. Gitea runner config adds `host.docker.internal:host-gateway`,
            // which provides a stable container-to-host route.
            dockerHost = "host.docker.internal";
        }

        dockerHost = dockerHost.Trim();

        // Prefer an IPv4 literal when possible.
        //
        // On Docker Desktop (Windows/WSL), "host.docker.internal" may resolve to both
        // IPv4 and IPv6 addresses, but our CI job containers run on an IPv4-only
        // Docker network. If the resolver returns the IPv6 address first, Npgsql will
        // try it and fail with "Network is unreachable". Selecting the IPv4 address
        // avoids that class of failure without requiring global runner networking
        // changes.
        if (TryResolveIpv4(dockerHost, out var ipv4))
        {
            return ipv4;
        }

        return dockerHost;
    }

    private static bool TryResolveIpv4(string hostOrAddress, out string ipv4)
    {
        ipv4 = string.Empty;

        var value = hostOrAddress.Trim();
        if (value.Length >= 2 && value[0] == '[' && value[^1] == ']')
        {
            value = value[1..^1];
        }

        if (IPAddress.TryParse(value, out var parsed) && parsed.AddressFamily == AddressFamily.InterNetwork)
        {
            if (IsRunningInContainer() && IPAddress.IsLoopback(parsed))
            {
                return false;
            }

            ipv4 = parsed.ToString();
            return true;
        }

        try
        {
            var addresses = Dns.GetHostAddresses(value);
            string? loopbackCandidate = null;
            foreach (var address in addresses)
            {
                if (address.AddressFamily == AddressFamily.InterNetwork)
                {
                    if (!IPAddress.IsLoopback(address))
                    {
                        ipv4 = address.ToString();
                        return true;
                    }

                    loopbackCandidate ??= address.ToString();
                }
            }

            if (!IsRunningInContainer() && loopbackCandidate is not null)
            {
                ipv4 = loopbackCandidate;
                return true;
            }
        }
        catch
        {
            // Ignore resolution failures and keep the original host.
        }

        return false;
    }

    private static bool TryRewritePostgresConnectionStringForContainer(
        string connectionString,
        string dockerHost,
        int? portOverride,
        out string rewritten)
    {
        // We only want to rewrite Postgres connection strings. If parsing fails,
        // treat it as non-Postgres and return false.
        try
        {
            var postgres = new NpgsqlConnectionStringBuilder(connectionString);
            var originalHost = postgres.Host;
            var originalPort = postgres.Port;

            var shouldRewriteHost = ShouldRewriteHostForContainer(originalHost);
            var shouldRewritePort = portOverride.HasValue && postgres.Port != portOverride.Value;

            if (!shouldRewriteHost && !shouldRewritePort)
            {
                rewritten = string.Empty;
                return false;
            }

            if (shouldRewriteHost)
            {
                postgres.Host = dockerHost;
            }

            if (shouldRewritePort)
            {
                postgres.Port = portOverride!.Value;
            }
            rewritten = postgres.ToString();

            // Never print the full connection string (it contains passwords).
            Console.WriteLine($"[TestFixture] Running in container: rewriting Postgres host '{originalHost}:{originalPort}' -> '{postgres.Host}:{postgres.Port}'.");

            return true;
        }
        catch
        {
            rewritten = string.Empty;
            return false;
        }
    }

    private static bool TryRewriteAzureStorageConnectionStringForContainer(
        string connectionString,
        string dockerHost,
        out string rewritten)
    {
        if (!connectionString.Contains("BlobEndpoint=", StringComparison.OrdinalIgnoreCase)
            && !connectionString.Contains("QueueEndpoint=", StringComparison.OrdinalIgnoreCase)
            && !connectionString.Contains("TableEndpoint=", StringComparison.OrdinalIgnoreCase))
        {
            rewritten = string.Empty;
            return false;
        }

        var blobPort = GetPortOverride("KOKENZ_AZURITE_BLOB_PORT");
        var queuePort = GetPortOverride("KOKENZ_AZURITE_QUEUE_PORT");
        var tablePort = GetPortOverride("KOKENZ_AZURITE_TABLE_PORT");

        var segments = connectionString.Split(';', StringSplitOptions.RemoveEmptyEntries);
        var builder = new StringBuilder();
        var mutated = false;

        foreach (var segment in segments)
        {
            var separatorIndex = segment.IndexOf('=');
            if (separatorIndex <= 0 || separatorIndex == segment.Length - 1)
            {
                builder.Append(segment).Append(';');
                continue;
            }

            var key = segment[..separatorIndex];
            var value = segment[(separatorIndex + 1)..];

            if (key.Equals("BlobEndpoint", StringComparison.OrdinalIgnoreCase))
            {
                value = RewriteEndpoint(value, dockerHost, blobPort, ref mutated);
            }
            else if (key.Equals("QueueEndpoint", StringComparison.OrdinalIgnoreCase))
            {
                value = RewriteEndpoint(value, dockerHost, queuePort, ref mutated);
            }
            else if (key.Equals("TableEndpoint", StringComparison.OrdinalIgnoreCase))
            {
                value = RewriteEndpoint(value, dockerHost, tablePort, ref mutated);
            }

            builder.Append(key).Append('=').Append(value).Append(';');
        }

        if (!mutated)
        {
            rewritten = string.Empty;
            return false;
        }

        rewritten = builder.ToString().TrimEnd(';');
        return true;
    }

    private static string RewriteEndpoint(string endpointValue, string dockerHost, int? portOverride, ref bool mutated)
    {
        if (!Uri.TryCreate(endpointValue, UriKind.Absolute, out var endpoint))
        {
            return endpointValue;
        }

        var uriBuilder = new UriBuilder(endpoint)
        {
            Host = dockerHost
        };

        if (portOverride.HasValue && portOverride.Value > 0)
        {
            uriBuilder.Port = portOverride.Value;
        }

        var rewritten = uriBuilder.Uri.ToString().TrimEnd('/');
        if (!string.Equals(rewritten, endpointValue, StringComparison.OrdinalIgnoreCase))
        {
            mutated = true;
        }

        return rewritten;
    }

    private static int? GetPortOverride(string envVar)
    {
        var value = Environment.GetEnvironmentVariable(envVar);
        return int.TryParse(value, out var port) && port > 0 ? port : (int?)null;
    }

    private static int? GetPostgresPortOverride(DistributedApplication app, string resourceName, string endpointName)
    {
        if (!IsRunningInContainer())
        {
            return null;
        }

        var portOverride = Environment.GetEnvironmentVariable("KOKENZ_POSTGRES_HOST_PORT");
        if (int.TryParse(portOverride, out var parsedPort) && parsedPort > 0)
        {
            Console.WriteLine($"[TestFixture] Using explicit Postgres host port override '{parsedPort}'.");
            return parsedPort;
        }

        if (TryGetEndpointPort(app, resourceName, endpointName, KnownNetworkIdentifiers.PublicInternet, out var port))
        {
            return port;
        }

        if (TryGetEndpointPort(app, resourceName, endpointName, KnownNetworkIdentifiers.LocalhostNetwork, out port))
        {
            return port;
        }

        return null;
    }

    private static bool TryGetEndpointPort(
        DistributedApplication app,
        string resourceName,
        string endpointName,
        NetworkIdentifier network,
        out int port)
    {
        try
        {
            var endpoint = app.GetEndpointForNetwork(resourceName, network, endpointName: endpointName);
            port = endpoint.Port;
            return true;
        }
        catch
        {
            port = default;
            return false;
        }
    }

    private static bool ShouldRewriteHostForContainer(string? host)
    {
        if (IsLocalhost(host))
        {
            return true;
        }

        // In CI, Aspire may return an IPv6 literal host for resources. Our job containers
        // run on an IPv4-only Docker network (no IPv6 routing), so connecting to IPv6
        // fails with "Network is unreachable".
        return IsIpv6Literal(host);
    }

    private static bool IsIpv6Literal(string? host)
    {
        if (string.IsNullOrWhiteSpace(host))
        {
            return false;
        }

        var value = host.Trim();
        if (value.Length >= 2 && value[0] == '[' && value[^1] == ']')
        {
            value = value[1..^1];
        }

        return IPAddress.TryParse(value, out var ip)
               && ip.AddressFamily == AddressFamily.InterNetworkV6;
    }

    private static string RewriteCommonLocalhosts(string connectionString, string dockerHost) =>
        connectionString
            .Replace("0.0.0.0", dockerHost, StringComparison.OrdinalIgnoreCase)
            .Replace("127.0.0.1", dockerHost, StringComparison.OrdinalIgnoreCase)
            .Replace("localhost", dockerHost, StringComparison.OrdinalIgnoreCase);

    private static bool IsRunningInContainer()
    {
        var env = Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER");
        if (string.Equals(env, "true", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        // Used by many container runtimes and does not require platform-specific APIs.
        return File.Exists("/.dockerenv");
    }

    private static bool IsLocalhost(string? host)
    {
        if (string.IsNullOrWhiteSpace(host))
        {
            return false;
        }

        return string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase)
               || string.Equals(host, "127.0.0.1", StringComparison.OrdinalIgnoreCase)
               || string.Equals(host, "0.0.0.0", StringComparison.OrdinalIgnoreCase);
    }

    private static async Task VerifyAppDbConnectionAsync(
        IServiceProvider services,
        string expectedConnectionString,
        CancellationToken cancellationToken)
    {
        using var scope = services.CreateScope();
        var appDb = scope.ServiceProvider.GetRequiredService<AppDb>();
        var actualConnectionString = appDb.Database.GetDbConnection().ConnectionString;

        var expected = new NpgsqlConnectionStringBuilder(expectedConnectionString);
        var actual = new NpgsqlConnectionStringBuilder(actualConnectionString);
        if (!string.Equals(expected.Host, actual.Host, StringComparison.OrdinalIgnoreCase)
            || expected.Port != actual.Port
            || !string.Equals(expected.Database, actual.Database, StringComparison.Ordinal)
            || !string.Equals(expected.Username, actual.Username, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"AppDb connection mismatch. Expected {FormatConnectionInfo(expectedConnectionString)}, " +
                $"found {FormatConnectionInfo(actualConnectionString)}.");
        }

        try
        {
            if (!await appDb.Database.CanConnectAsync(cancellationToken))
            {
                throw new InvalidOperationException(
                    $"AppDb CanConnectAsync returned false for {FormatConnectionInfo(actualConnectionString)}.");
            }

            await appDb.Database.OpenConnectionAsync(cancellationToken);
            await appDb.Database.CloseConnectionAsync();
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                $"AppDb failed to connect using {FormatConnectionInfo(actualConnectionString)}.",
                ex);
        }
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
        private readonly IReadOnlyDictionary<string, string?> _overrides;

        public KokenzWebApplicationFactory(IReadOnlyDictionary<string, string?> overrides)
        {
            _overrides = overrides;
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment(Environments.Development);
            builder.ConfigureAppConfiguration((_, config) =>
            {
                var overrides = new Dictionary<string, string?>
                {
                    ["Billing:Stripe:WebhookSecret"] = "whsec_test",
                    ["Billing:Stripe:ToleranceSeconds"] = "0",
                    ["Billing:Stripe:ReuseInactivePrices"] = "true"
                };
                foreach (var kvp in _overrides)
                {
                    overrides[kvp.Key] = kvp.Value;
                }
                config.AddInMemoryCollection(overrides);
            });

            builder.ConfigureServices(services =>
            {
                services.AddAuthentication(TestAuthHandler.SchemeName)
                    .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, _ => { });

                services.PostConfigure<AuthenticationOptions>(options =>
                {
                    options.DefaultAuthenticateScheme = TestAuthHandler.SchemeName;
                    options.DefaultChallengeScheme = TestAuthHandler.SchemeName;
                    options.DefaultScheme = TestAuthHandler.SchemeName;
                });
            });
        }

        protected override IHost CreateHost(IHostBuilder builder)
        {
            var snapshot = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
            try
            {
                ApplyEnvironmentConnectionStrings(snapshot);
                return base.CreateHost(builder);
            }
            finally
            {
                RestoreEnvironmentSnapshot(snapshot);
            }
        }

        private void ApplyEnvironmentConnectionStrings(Dictionary<string, string?> snapshot)
        {
            foreach (var kvp in _overrides)
            {
                if (!kvp.Key.StartsWith("ConnectionStrings:", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var envKey = kvp.Key.Replace(":", "__", StringComparison.Ordinal);
                snapshot[envKey] = Environment.GetEnvironmentVariable(envKey);
                Environment.SetEnvironmentVariable(envKey, kvp.Value);
            }
        }

        private static void RestoreEnvironmentSnapshot(Dictionary<string, string?> snapshot)
        {
            foreach (var kvp in snapshot)
            {
                Environment.SetEnvironmentVariable(kvp.Key, kvp.Value);
            }
        }
    }

}
