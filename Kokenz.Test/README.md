# Kokenz.Test

## Stripe sandbox integration tests
- Requires `Billing:Stripe:SecretKey` in user secrets or environment.
- Optional lookup key prefix: `Billing:Stripe:LookupKeyPrefix`.
- Optional lookup key controls: `Billing:Stripe:LookupKeyIncludeCurrency`, `Billing:Stripe:LookupKeyIncludeAmount`.
- Optional Stripe price activation sync: `Billing:Stripe:SyncPriceActiveState=false` (keeps Stripe prices active when plan prices are deactivated).
- Cleanup toggle:
  - `Billing:Stripe:TestCleanup=true` (config) or `STRIPE_TEST_CLEANUP=true` (env) to deactivate created Stripe prices/products after tests.
  - Defaults to `false` to allow inspecting created data locally.
  - `CI=true` also enables cleanup by default.

## Test configuration scope (AppHost)
- Tests treat process environment variables as read-only.
- Per-fixture overrides are applied via `DistributedApplicationTestingBuilder` configuration so parallel runs stay isolated.
- AppHost forwards test-only settings like `Billing:Stripe:UseTestStub` and `Billing:Seed:ProviderPriceIds:*` to `kokenz-web` when provided.

## E2E external target
- Set `KOKENZ_E2E_BASE_URL` to run Playwright tests against an existing preview site instead of starting Aspire.

## Startup troubleshooting (Aspire)
If integration tests fail with a timeout during `StartAsync`, check these first:
- Ensure `AppHost:EnableMaui=false` for tests. A DevTunnel resource can block startup even when containers are ready.
- Verify config precedence: `appsettings.Development.json` can override in-memory config if it is loaded later.
- Inspect DCP logs under `%TEMP%\\aspire-dcp*` to confirm containers are Ready while `StartAsync` still waits.

### Example: per-fixture MAUI toggle
```csharp
var builder = await DistributedApplicationTestingBuilder.CreateAsync<Projects.Kokenz_AppHost>(
    Array.Empty<string>(),
    configureBuilder: (_, hostSettings) =>
    {
        hostSettings.EnvironmentName = Environments.Development;
        hostSettings.Configuration ??= new ConfigurationManager();
        hostSettings.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["AppHost:EnableMaui"] = "false"
        });
    });
```
