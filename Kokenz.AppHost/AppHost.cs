using Aspire.Hosting.ApplicationModel;
using Microsoft.Extensions.Configuration;

var builder = DistributedApplication.CreateBuilder(args);
// Load AppHost user secrets (aligned to the web app secrets store in the csproj).
builder.Configuration.AddUserSecrets(typeof(Program).Assembly, optional: true);
var executionContext = builder.ExecutionContext;

var environmentName = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT")
                      ?? Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")
                      ?? "Production";
var issuerUri = ResolveIssuerUri(builder.Configuration);
var stripeSecretKey = builder.Configuration.GetValue<string>("Billing:Stripe:SecretKey");
var stripeWebhookSecret = builder.Configuration.GetValue<string>("Billing:Stripe:WebhookSecret");
var stripeCliEnabled = builder.Configuration.GetValue("Billing:Stripe:EnableCli", true);
var postmarkServerToken = builder.Configuration.GetValue<string>("Messaging:Postmark:ServerToken");
var postmarkMessageStream = builder.Configuration.GetValue<string>("Messaging:Postmark:MessageStream");

var postgres = builder.AddPostgres("kokenz-postgres")
    .WithImageTag("18");

var kokenzDatabase = postgres.AddDatabase("kokenz");

var storage = builder.AddAzureStorage("storage");

if (!executionContext.IsPublishMode && builder.Configuration.GetValue("Storage:UseEmulator", true))
{
    storage.RunAsEmulator(emulator => emulator.WithDataVolume());
}

var kokenzContainer = storage.AddBlobContainer("kokenz-storage", "kokenz");

var kokenzMigrations = !executionContext.IsPublishMode
    ? builder.AddProject<Projects.Kokenz_Migrations>("kokenz-migrations")
        .WithEnvironment("DOTNET_ENVIRONMENT", environmentName)
        .WithEnvironment("ASPNETCORE_ENVIRONMENT", environmentName)
        .WithEnvironment("Auth__Authority", issuerUri)
        .WithEnvironment("Auth__IssuerUri", issuerUri)
        .WithReference(kokenzDatabase)
        .WaitFor(postgres)
    : null;

var kokenzWeb = builder.AddProject<Projects.Kokenz_Web>("kokenz-web", launchProfileName: "https")
    .WithEnvironment("DOTNET_ENVIRONMENT", environmentName)
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", environmentName)
    .WithEnvironment("Auth__Authority", issuerUri)
    .WithEnvironment("Auth__IssuerUri", issuerUri)
    .WithReference(kokenzDatabase)
    .WithReference(kokenzContainer)
    .WaitFor(postgres);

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

await builder.Build().RunAsync();

static string ResolveIssuerUri(IConfiguration configuration)
{
    var issuerUri = configuration.GetValue<string>("Auth:IssuerUri")
                   ?? configuration.GetValue<string>("Auth:Authority");
    if (!string.IsNullOrWhiteSpace(issuerUri))
    {
        return issuerUri;
    }

    return "https://localhost:7085";
}
