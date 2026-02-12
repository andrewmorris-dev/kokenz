using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Azure;
using Aspire.Hosting.Docker;
using Microsoft.Extensions.Configuration;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

var builder = DistributedApplication.CreateBuilder(args);
// Load AppHost user secrets (aligned to the web app secrets store in the csproj).
builder.Configuration.AddUserSecrets(typeof(Program).Assembly, optional: true);
var executionContext = builder.ExecutionContext;

// Publish target: Docker Compose (used for CI preview stacks).
// The AppHost is still the source of truth for topology; Docker Compose becomes the long-lived runtime.
builder.AddDockerComposeEnvironment("compose")
    .WithDashboard(enabled: false);

var environmentName = builder.Environment.EnvironmentName;
if (string.IsNullOrWhiteSpace(environmentName))
{
    environmentName = "Production";
}
var issuerUri = ResolveIssuerUri(builder.Configuration);
var stripeSecretKey = builder.Configuration.GetValue<string>("Billing:Stripe:SecretKey");
var stripeWebhookSecret = builder.Configuration.GetValue<string>("Billing:Stripe:WebhookSecret");
var stripeUseTestStub = builder.Configuration["Billing:Stripe:UseTestStub"];
var stripeCliEnabled = builder.Configuration.GetValue("Billing:Stripe:EnableCli", true);
var postmarkServerToken = builder.Configuration.GetValue<string>("Messaging:Postmark:ServerToken");
var postmarkMessageStream = builder.Configuration.GetValue<string>("Messaging:Postmark:MessageStream");
var emailDeliveryEnabled = builder.Configuration.GetValue<bool?>("Messaging:Email:DeliveryEnabled");
var enableMaui = builder.Configuration.GetValue("AppHost:EnableMaui", false);
var mauiTargets = ResolveMauiTargets(builder.Configuration);
var useAndroidRunnerWorkaround = builder.Configuration.GetValue("AppHost:UseAndroidRunnerWorkaround", true);
var devTunnelId = enableMaui ? ResolveDevTunnelId(builder.Configuration) : null;
var seedProviderPriceIds = builder.Configuration.GetSection("Billing:Seed:ProviderPriceIds");

if (!executionContext.IsPublishMode && enableMaui)
{
    EnsureDevTunnelCliAvailable(builder.Configuration);
}

IResourceBuilder<PostgresServerResource> postgres;
var postgresPassword = Environment.GetEnvironmentVariable("POSTGRES_PASSWORD");
if (string.IsNullOrWhiteSpace(postgresPassword))
{
    // Backward-compat for older CI runs.
    postgresPassword = Environment.GetEnvironmentVariable("KOKENZ_POSTGRES_PASSWORD");
}
if (!string.IsNullOrWhiteSpace(postgresPassword))
{
    var passwordParam = builder.AddParameter("postgres-password", postgresPassword, secret: true);
    postgres = builder.AddPostgres("kokenz-postgres", password: passwordParam);
}
else
{
    postgres = builder.AddPostgres("kokenz-postgres");
}

postgres.WithImageTag("18");
// Ensure a fresh Postgres container creates the application database up-front.
// Without this, migrations can loop forever on CanConnect when the target DB does not yet exist.
postgres.WithEnvironment("POSTGRES_DB", "kokenz");

var useExternalEndpoints = string.Equals(
    Environment.GetEnvironmentVariable("KOKENZ_ASPIRE_EXTERNAL_ENDPOINTS"),
    "true",
    StringComparison.OrdinalIgnoreCase);
var externalPostgresPort = Environment.GetEnvironmentVariable("KOKENZ_POSTGRES_HOST_PORT");
var externalPostgresPortValue = int.TryParse(externalPostgresPort, out var parsedPort) && parsedPort > 0
    ? parsedPort
    : (int?)null;
var azuriteBlobPort = Environment.GetEnvironmentVariable("KOKENZ_AZURITE_BLOB_PORT");
var azuriteQueuePort = Environment.GetEnvironmentVariable("KOKENZ_AZURITE_QUEUE_PORT");
var azuriteTablePort = Environment.GetEnvironmentVariable("KOKENZ_AZURITE_TABLE_PORT");
var azuriteBlobPortValue = int.TryParse(azuriteBlobPort, out var parsedBlobPort) && parsedBlobPort > 0
    ? parsedBlobPort
    : (int?)null;
var azuriteQueuePortValue = int.TryParse(azuriteQueuePort, out var parsedQueuePort) && parsedQueuePort > 0
    ? parsedQueuePort
    : (int?)null;
var azuriteTablePortValue = int.TryParse(azuriteTablePort, out var parsedTablePort) && parsedTablePort > 0
    ? parsedTablePort
    : (int?)null;

if (useExternalEndpoints)
{
    // CI runs tests inside a job container while Aspire resources run on the host Docker daemon.
    // Expose Postgres on 0.0.0.0 so the job container can connect via host.docker.internal.
    postgres.WithEndpointProxySupport(false)
        .WithEndpoint("tcp", endpoint =>
        {
            endpoint.TargetHost = "0.0.0.0";
            endpoint.IsExternal = true;
            if (externalPostgresPortValue.HasValue)
            {
                endpoint.Port = externalPostgresPortValue.Value;
            }
        }, createIfNotExists: true);
}

var kokenzDatabase = postgres.AddDatabase("kokenz");

var storage = builder.AddAzureStorage("storage");

if (builder.Configuration.GetValue("Storage:UseEmulator", true))
{
    storage.RunAsEmulator(emulator =>
    {
        emulator.WithDataVolume();

        if (executionContext.IsPublishMode)
        {
            emulator.PublishAsDockerComposeService((_, _) => { });
        }

        if (useExternalEndpoints)
        {
            emulator.WithEndpointProxySupport(false);

            ConfigureExternalEmulatorEndpoint(emulator, "blob", azuriteBlobPortValue);
            ConfigureExternalEmulatorEndpoint(emulator, "queue", azuriteQueuePortValue);
            ConfigureExternalEmulatorEndpoint(emulator, "table", azuriteTablePortValue);
        }
    });
}

var kokenzContainer = storage.AddBlobContainer("kokenz-storage", "kokenz");

var migrationsEnabled = builder.Configuration.GetValue("AppHost:EnableMigrations", true);
var kokenzMigrations = migrationsEnabled
    ? builder.AddProject<Projects.Kokenz_Migrations>("kokenz-migrations")
        .WithEnvironment("DOTNET_ENVIRONMENT", environmentName)
        .WithEnvironment("ASPNETCORE_ENVIRONMENT", environmentName)
        .WithEnvironment("Outbox__Enabled", "false")
        .WithReference(kokenzDatabase)
        .WaitFor(postgres)
    : null;

if (kokenzMigrations is not null && !string.IsNullOrWhiteSpace(issuerUri))
{
    kokenzMigrations
        .WithEnvironment("Auth__Authority", issuerUri)
        .WithEnvironment("Auth__IssuerUri", issuerUri);
}

var webLaunchProfileName = executionContext.IsPublishMode ? "http" : "https";
var kokenzWeb = builder.AddProject<Projects.Kokenz_Web>("kokenz-web", launchProfileName: webLaunchProfileName)
    .WithEnvironment("DOTNET_ENVIRONMENT", environmentName)
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", environmentName)
    .WithReference(kokenzDatabase)
    .WithReference(kokenzContainer)
    .WaitFor(postgres);

if (!string.IsNullOrWhiteSpace(issuerUri))
{
    kokenzWeb
        .WithEnvironment("Auth__Authority", issuerUri)
        .WithEnvironment("Auth__IssuerUri", issuerUri);
}

if (!string.IsNullOrWhiteSpace(stripeUseTestStub))
{
    kokenzWeb.WithEnvironment("Billing__Stripe__UseTestStub", stripeUseTestStub);
}

ApplySeedProviderPriceIds(kokenzWeb);
if (kokenzMigrations is not null)
{
    ApplySeedProviderPriceIds(kokenzMigrations);
}

if (!executionContext.IsPublishMode && enableMaui)
{
    var kokenzWebTunnel = string.IsNullOrWhiteSpace(devTunnelId)
        ? builder.AddDevTunnel("kokenz-web-tunnel")
        : builder.AddDevTunnel("kokenz-web-tunnel", devTunnelId);

    kokenzWebTunnel
        .WithReference(kokenzWeb.GetEndpoint("https"))
        .WithAnonymousAccess();

    var kokenzMaui = builder.AddMauiProject("kokenz-maui", "../Kokenz/Kokenz.csproj");

    if (ShouldEnableMauiTarget(mauiTargets, "android", "android-emulator"))
    {
        if (useAndroidRunnerWorkaround)
        {
            var androidTargetsPath = CreateAndroidEnvironmentTargetsFile();
            var mauiProjectPath = ResolveMauiProjectPath();
            var mauiWorkingDirectory = Path.GetDirectoryName(mauiProjectPath) ?? Directory.GetCurrentDirectory();

            builder.AddExecutable(
                    "kokenz-maui-android-emulator",
                    "dotnet",
                    mauiWorkingDirectory,
                    "run",
                    "--project",
                    mauiProjectPath,
                    "-f",
                    "net10.0-android",
                    "-p:AdbTarget=-e",
                    $"-p:CustomAfterMicrosoftCommonTargets={androidTargetsPath}")
                .WithExplicitStart()
                .WithEnvironment("KOKENZ_WEB_HTTPS", kokenzWebTunnel.GetEndpoint("https"))
                .WithReference(kokenzWeb, kokenzWebTunnel);
        }
        else
        {
            kokenzMaui.AddAndroidEmulator()
                .WithReference(kokenzWeb, kokenzWebTunnel)
                .WithOtlpDevTunnel();
        }
    }

    if (ShouldEnableMauiTarget(mauiTargets, "ios", "ios-simulator"))
    {
        kokenzMaui.AddiOSSimulator()
            .WithReference(kokenzWeb, kokenzWebTunnel)
            .WithOtlpDevTunnel();
    }

    if (ShouldEnableMauiTarget(mauiTargets, "windows", "windows-device"))
    {
        kokenzMaui.AddWindowsDevice()
            .WithReference(kokenzWeb);
    }

    if (ShouldEnableMauiTarget(mauiTargets, "maccatalyst", "maccatalyst-device", "mac-catalyst"))
    {
        kokenzMaui.AddMacCatalystDevice()
            .WithReference(kokenzWeb);
    }
}

if (!string.IsNullOrWhiteSpace(stripeSecretKey))
{
    kokenzWeb.WithEnvironment("Billing__Stripe__SecretKey", stripeSecretKey);
}

if (!string.IsNullOrWhiteSpace(stripeWebhookSecret))
{
    kokenzWeb.WithEnvironment("Billing__Stripe__WebhookSecret", stripeWebhookSecret);
}

if (!string.IsNullOrWhiteSpace(postmarkServerToken))
{
    kokenzWeb.WithEnvironment("Messaging__Postmark__ServerToken", postmarkServerToken);
}

if (!string.IsNullOrWhiteSpace(postmarkMessageStream))
{
    kokenzWeb.WithEnvironment("Messaging__Postmark__MessageStream", postmarkMessageStream);
}

if (emailDeliveryEnabled is not null)
{
    kokenzWeb.WithEnvironment("Messaging__Email__DeliveryEnabled", emailDeliveryEnabled.Value ? "true" : "false");
}

if (!executionContext.IsPublishMode && stripeCliEnabled && !string.IsNullOrWhiteSpace(stripeSecretKey))
{
    var forwardTo = ReferenceExpression.Create(
        $"{kokenzWeb.GetEndpoint("https")}/api/billing/webhooks/stripe");

    builder.AddContainer("stripe-cli", "stripe/stripe-cli")
        .WithEnvironment("STRIPE_API_KEY", stripeSecretKey)
        .WithArgs(
            "listen",
            "--forward-to",
            forwardTo,
            "--events",
            "checkout.session.completed,customer.subscription.created,customer.subscription.updated,customer.subscription.deleted",
            "--skip-verify")
        .WaitFor(kokenzWeb);
}

if (kokenzMigrations is not null)
{
    kokenzWeb.WaitForCompletion(kokenzMigrations);
}

// When publishing to Docker Compose, publish the topology as long-lived containers.
if (executionContext.IsPublishMode)
{
    postgres.PublishAsDockerComposeService((_, _) => { });

    if (kokenzMigrations is not null)
    {
        kokenzMigrations.PublishAsDockerComposeService((_, _) => { });
    }

    // Expose the web app on a stable, CI-allocated host port.
    // The compose file uses env var substitution so CI can provide/hold the port value.
    kokenzWeb.PublishAsDockerComposeService((dockerService, service) =>
    {
        // Ports is optional in the YAML model and may be null if nothing was set by default.
        service.Ports = new List<string>
        {
            "${PREVIEW_BIND_IP:-0.0.0.0}:${KOKENZ_PREVIEW_PORT}:8080"
        };
    });
}

await builder.Build().RunAsync();

static void ConfigureExternalEmulatorEndpoint(
    IResourceBuilder<AzureStorageEmulatorResource> emulator,
    string endpointName,
    int? hostPort)
{
    emulator.WithEndpoint(endpointName, endpoint =>
    {
        endpoint.TargetHost = "0.0.0.0";
        endpoint.IsExternal = true;

        if (hostPort.HasValue)
        {
            endpoint.Port = hostPort.Value;
        }
    }, createIfNotExists: true);
}

void ApplySeedProviderPriceIds(IResourceBuilder<ProjectResource> resource)
{
    foreach (var entry in seedProviderPriceIds.AsEnumerable())
    {
        if (string.IsNullOrWhiteSpace(entry.Key) || string.IsNullOrWhiteSpace(entry.Value))
        {
            continue;
        }

        var envKey = entry.Key.Replace(":", "__");
        resource.WithEnvironment(envKey, entry.Value);
    }
}

static void EnsureDevTunnelCliAvailable(IConfiguration configuration)
{
    var cliPath = ResolveDevTunnelCliPath(configuration);
    if (string.IsNullOrWhiteSpace(cliPath))
    {
        throw new InvalidOperationException(
            "Dev tunnels require the devtunnel CLI. Install it, run 'devtunnel user login', " +
            "or set DevTunnels:CliPath/DEV_TUNNEL_CLI_PATH to the full path of devtunnel.");
    }

    EnsureCliOnPath(cliPath);

    try
    {
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = cliPath,
                Arguments = "--version",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            }
        };

        if (!process.Start())
        {
            throw new InvalidOperationException("Unable to start devtunnel CLI.");
        }

        if (!process.WaitForExit(5000) || process.ExitCode != 0)
        {
            var error = process.StandardError.ReadToEnd();
            throw new InvalidOperationException(
                $"Dev tunnels require the devtunnel CLI. Install it and run 'devtunnel user login'. Error: {error}");
        }
    }
    catch (Win32Exception ex)
    {
        throw new InvalidOperationException(
            "Dev tunnels require the devtunnel CLI. Install it, run 'devtunnel user login', " +
            "or set DevTunnels:CliPath/DEV_TUNNEL_CLI_PATH to the full path of devtunnel.", ex);
    }
}

static void EnsureCliOnPath(string cliPath)
{
    if (!Path.IsPathFullyQualified(cliPath))
    {
        return;
    }

    var directory = Path.GetDirectoryName(cliPath);
    if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory))
    {
        return;
    }

    var currentPath = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
    var separator = Path.PathSeparator;
    var segments = currentPath.Split(separator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    var normalizedDirectory = Path.GetFullPath(directory);

    foreach (var segment in segments)
    {
        var normalizedSegment = Path.GetFullPath(segment);
        if (OperatingSystem.IsWindows())
        {
            if (string.Equals(normalizedSegment, normalizedDirectory, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }
        }
        else if (string.Equals(normalizedSegment, normalizedDirectory, StringComparison.Ordinal))
        {
            return;
        }
    }

    var updatedPath = string.IsNullOrWhiteSpace(currentPath)
        ? directory
        : $"{directory}{separator}{currentPath}";

    Environment.SetEnvironmentVariable("PATH", updatedPath);
}

static string? ResolveDevTunnelCliPath(IConfiguration configuration)
{
    var configuredPath = configuration.GetValue<string>("DevTunnels:CliPath")
                         ?? Environment.GetEnvironmentVariable("DEV_TUNNEL_CLI_PATH");
    if (!string.IsNullOrWhiteSpace(configuredPath))
    {
        return File.Exists(configuredPath) ? configuredPath : null;
    }

    // Prefer PATH if available.
    if (IsOnPath("devtunnel"))
    {
        return "devtunnel";
    }

    if (OperatingSystem.IsWindows())
    {
        var programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var candidates = new List<string>
        {
            Path.Combine(programFiles, "Microsoft Dev Tunnels", "devtunnel.exe"),
            Path.Combine(programFiles, "devtunnel", "devtunnel.exe")
        };

        var winGetPackages = Path.Combine(localAppData, "Microsoft", "WinGet", "Packages");
        if (Directory.Exists(winGetPackages))
        {
            candidates.AddRange(Directory.EnumerateFiles(winGetPackages, "devtunnel.exe", SearchOption.AllDirectories));
        }

        return candidates.FirstOrDefault(File.Exists);
    }

    if (OperatingSystem.IsMacOS())
    {
        var candidates = new[]
        {
            "/opt/homebrew/bin/devtunnel",
            "/usr/local/bin/devtunnel",
            "/usr/bin/devtunnel"
        };

        return candidates.FirstOrDefault(File.Exists);
    }

    var linuxCandidates = new[]
    {
        "/usr/local/bin/devtunnel",
        "/usr/bin/devtunnel"
    };

    return linuxCandidates.FirstOrDefault(File.Exists);
}

static bool IsOnPath(string command)
{
    try
    {
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = OperatingSystem.IsWindows() ? "where" : "which",
                Arguments = command,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            }
        };

        if (!process.Start())
        {
            return false;
        }

        process.WaitForExit(3000);
        return process.ExitCode == 0;
    }
    catch
    {
        return false;
    }
}

static string? ResolveIssuerUri(IConfiguration configuration)
{
    var issuerUri = configuration.GetValue<string>("Auth:IssuerUri")
                   ?? configuration.GetValue<string>("Auth:Authority");
    if (string.IsNullOrWhiteSpace(issuerUri))
    {
        return null;
    }

    return issuerUri.Trim();
}

static string? ResolveDevTunnelId(IConfiguration configuration)
{
    var tunnelId = configuration.GetValue<string>("DevTunnels:KokenzWebTunnelId")
                   ?? configuration.GetValue<string>("DevTunnels:TunnelId");
    if (string.IsNullOrWhiteSpace(tunnelId))
    {
        return null;
    }

    tunnelId = tunnelId.Trim();
    var pattern = new Regex("^[a-z0-9][a-z0-9-]{1,58}[a-z0-9]$", RegexOptions.Compiled);
    if (!pattern.IsMatch(tunnelId))
    {
        throw new InvalidOperationException(
            $"Dev tunnel id '{tunnelId}' is invalid. Use lowercase letters, digits, and dashes; " +
            "2-60 characters; must start and end with a letter or digit.");
    }

    return tunnelId;
}

static string ResolveMauiProjectPath()
{
    var baseDirectory = AppContext.BaseDirectory;
    return Path.GetFullPath(Path.Combine(baseDirectory, "..", "..", "..", "..", "Kokenz", "Kokenz.csproj"));
}

static string CreateAndroidEnvironmentTargetsFile()
{
    var tempDirectory = Path.Combine(Path.GetTempPath(), "kokenz-android-env");
    Directory.CreateDirectory(tempDirectory);

    var filePath = Path.Combine(tempDirectory, $"kokenz-android-env-{Guid.NewGuid():N}.targets");
    var content = """
        <?xml version="1.0" encoding="utf-8"?>
        <Project>
          <Target Name="KokenzAddAndroidEnvironment" BeforeTargets="_GenerateEnvironmentFiles" Condition="'$(KOKENZ_WEB_HTTPS)' != ''">
            <ItemGroup>
              <_GeneratedAndroidEnvironment Include="KOKENZ_WEB_HTTPS=$(KOKENZ_WEB_HTTPS)" />
              <_GeneratedAndroidEnvironment Include="SERVICES__KOKENZ-WEB__HTTPS__0=$(KOKENZ_WEB_HTTPS)" />
            </ItemGroup>
            <Delete Files="$(_AndroidStampDirectory)_GeneratePackageManagerJava.stamp" />
          </Target>
        </Project>
        """;

    File.WriteAllText(filePath, content, Encoding.UTF8);
    return filePath;
}

static HashSet<string> ResolveMauiTargets(IConfiguration configuration)
{
    var configuredTargets = configuration.GetSection("AppHost:MauiTargets").Get<string[]>();
    var configProvided = configuredTargets is { Length: > 0 };

    if (!configProvided)
    {
        return new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "all" };
    }

    var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    foreach (var target in configuredTargets!)
    {
        var normalized = target?.Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            continue;
        }

        normalized = normalized.Replace('_', '-');
        set.Add(normalized);
    }

    if (set.Contains("none") || set.Contains("off"))
    {
        set.Clear();
    }

    return set;
}

static bool ShouldEnableMauiTarget(HashSet<string> targets, params string[] names)
{
    if (targets.Contains("all"))
    {
        return true;
    }

    foreach (var name in names)
    {
        if (targets.Contains(name))
        {
            return true;
        }
    }

    return false;
}
