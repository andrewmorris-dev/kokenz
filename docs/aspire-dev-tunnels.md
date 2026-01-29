# Aspire Dev Tunnels (MAUI + Web)

## Why we use this
Dev Tunnels give us a single HTTPS URL that works across:
- Android emulator
- Android device
- iOS simulator
- iOS device

This avoids adb reverse, 10.0.2.2, or platform-specific setup. Aspire maps the tunnel to the web app's current port automatically, so ephemeral ports are fine.

## Prerequisites
- .NET Aspire AppHost runs locally.
- Dev Tunnels CLI is installed and available on PATH.
- You are signed in to the Dev Tunnels CLI.

The AppHost performs a startup check for the `devtunnel` CLI and will fail fast if it is missing.
If Rider/AppHost can't find the CLI on PATH, set an explicit path:
- `DevTunnels:CliPath` in `Kokenz.AppHost/appsettings.Development.json`, or
- `DEV_TUNNEL_CLI_PATH` environment variable.

## Stable tunnel ID (required for Google/external auth)
External OAuth providers require **stable redirect URLs**. To keep the dev tunnel URL stable across runs, configure
a tunnel ID in local config:

**PowerShell (recommended for local dev):**
```powershell
$env:DevTunnels__KokenzWebTunnelId = "kokenz-dev-<your-unique-id>"
```

**Or via appsettings.Development.json (if you want it shared on your machine):**
```json
{
  "DevTunnels": {
    "KokenzWebTunnelId": "kokenz-dev-<your-unique-id>"
  }
}
```

Rules (enforced at startup):
- 2–60 chars
- lowercase letters, digits, and dashes only
- must start and end with a letter or digit

Once the tunnel ID is set, register the tunnel URL with external providers (e.g., Google):
```
https://<your-tunnel-id>.devtunnels.ms/signin-google
```

## Install Dev Tunnels CLI
Pick the install method for your OS.

### Windows (recommended)
```powershell
winget install Microsoft.devtunnel
```

Optional upgrade:
```powershell
winget upgrade Microsoft.devtunnel
```

### Windows (manual download)
```powershell
Invoke-WebRequest -Uri https://aka.ms/TunnelsCliDownload/win-x64 -OutFile devtunnel.exe
.\devtunnel.exe -h
```

If you use the manual download, add the folder containing `devtunnel.exe` to PATH.

### macOS (Homebrew)
```bash
brew install --cask devtunnel
```

### macOS / Linux (script)
```bash
curl -sL https://aka.ms/DevTunnelCliInstall | bash
```

### Log in (required once per machine)
```bash
devtunnel user login
```

Verify:
```bash
devtunnel --version
```

## How it works in this repo
- AppHost registers a dev tunnel resource for `kokenz-web`.
- AppHost registers the MAUI app as a resource so it can be launched from the Aspire dashboard.
- The dev tunnel is created only in development (not publish mode).

## Running locally
1) Start the AppHost:

   ```powershell
   dotnet run --project Kokenz.AppHost
   ```

   The MAUI app is **disabled by default**. Enable it with either:

   ```powershell
   $env:AppHost__EnableMaui = "true"
   ```

   Or set the flag in `Kokenz.AppHost/appsettings.Development.json`:

   ```json
   {
     "AppHost": {
       "EnableMaui": true
     }
   }
   ```

2) Open the Aspire dashboard and find the `kokenz-web-tunnel` resource.

3) Use the tunnel's HTTPS URL as the authority for MAUI OIDC sign-in.

### Limit which MAUI targets start
By default, when MAUI is enabled, the AppHost registers Android emulator, iOS simulator, Windows device, and MacCatalyst device resources.
To only start specific targets, set `AppHost:MauiTargets`:

**Android emulator only (PowerShell):**
```powershell
$env:AppHost__MauiTargets__0 = "android-emulator"
```

**Android + iOS (appsettings.Development.json):**
```json
{
  "AppHost": {
    "MauiTargets": [ "android-emulator", "ios-simulator" ]
  }
}
```

Accepted values:
`android-emulator`, `ios-simulator`, `windows-device`, `maccatalyst-device`, or `all`.
You can also set `none` to disable all MAUI targets even if MAUI is enabled.

## How MAUI discovers the tunnel URL
The MAUI app reads the tunnel endpoint from Aspire service discovery configuration:
`services:kokenz-web:https:0`

When present, this value overrides `Auth:Authority` at startup so OIDC uses the tunnel automatically.

## Notes for later
- MAUI automatically discovers the tunnel authority from Aspire service discovery.
- Dev Tunnels are dev-only. Without a tunnel ID, the URL changes each run (fine for local testing).
- External OAuth providers (Google, Apple, etc.) require stable redirect URIs, so set a tunnel ID for local dev or disable externals in automated tests.

## Ephemeral tunnels for tests (Option 3: test fixture controls)
For parallel or ephemeral test runs, we want:
- **unique tunnel URL per run**
- **no external providers** (because redirect URIs would be unstable)

Recommended approach: set these in the **xUnit fixture** before AppHost starts.

**Disable stable tunnel ID (ephemeral URL per run):**
```csharp
Environment.SetEnvironmentVariable("DevTunnels__KokenzWebTunnelId", "");
```

**Disable external providers during tests:**
```csharp
Environment.SetEnvironmentVariable("Authentication__Google__ClientId", "");
Environment.SetEnvironmentVariable("Authentication__Google__ClientSecret", "");
```

This keeps local manual dev stable (with a tunnel ID) while tests stay fully ephemeral and parallel-safe.

If you later add other external providers, apply the same pattern to their config keys in the test fixture.

## Tests: avoid StartAsync hangs
If integration tests time out during `DistributedApplication.StartAsync` while containers are Ready,
check that DevTunnels are disabled. A non-container DevTunnel resource can keep Aspire waiting.

Recommended test overrides:
```
AppHost:EnableMaui = false
DevTunnels:KokenzWebTunnelId = ""
```

DCP logs live under `%TEMP%\\aspire-dcp*` and show container readiness vs. any resource that never becomes Ready.
