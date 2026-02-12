# Scripts

## `sonar-local.ps1`

Generate a machine-readable local static-analysis report (JSON) using SonarSource's Roslyn analyzers.

This is intended to complement "SonarQube for IDE" by producing a headless report Codex (or other tooling)
can parse and use to propose/fix changes on a local branch, without requiring a SonarQube server connection.

### What It Does

- Runs a `dotnet build` with Sonar analyzers enabled (opt-in).
- Emits SARIF (`*.sarif`) via Roslyn's `ErrorLog`.
- Post-processes SARIF into `artifacts/sonar-local/issues.json`.
- Applies `sonar.inclusions`/`sonar.exclusions` style globs read from `.sonarlint/sonarlint.json` (plus optional extra globs).
- Warns when exclusions drift between `.sonarlint/sonarlint.json` and `Directory.Build.props`.

### How It Works (High Level)

1. The build is invoked with:
   - `RunLocalSonarAnalyzers=true` (enables Sonar analyzer packages via `Directory.Build.props`).
   - `SonarLocalReportDir=<outdir>` (causes MSBuild to set `ErrorLog` and produce SARIF).
   - `BaseOutputPath=bin_build\\` (keeps build outputs isolated to avoid file-lock collisions with IDE/runtime builds).
2. The script reads SARIF results and produces a compact JSON payload of issues:
   - Default filter: only Sonar rule IDs like `S1234`.
   - Optional: include all diagnostics (`CA*`, `CS*`, etc).
3. Exclusions are applied by matching repo-relative forward-slash paths against sonar-style glob patterns.

### Usage

Run against the first `*.slnx`/`*.sln` found in the repo root:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\sonar-local.ps1
```

Run against a specific project/solution:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\sonar-local.ps1 -Path path\to\YourApp.csproj
```

Run analysis + refresh suppressions + rebuild once (updates `.editorconfig` from `scripts/sonar-suppressions.json`):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\sonar-local.ps1 -Path path\to\YourApp.csproj -UpdateSuppressions
```

Skip restore:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\sonar-local.ps1 -NoRestore
```

Notes on restore:
- By default, `sonar-local.ps1` runs `dotnet restore --force-evaluate` with `RunLocalSonarAnalyzers=true` so the conditional analyzer packages are present in `project.assets.json`.
- Use `-NoRestore` only if you've already restored with `RunLocalSonarAnalyzers=true` (otherwise you may get `0` Sonar issues).

Parse existing SARIF without building (fast iteration on glob patterns):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\sonar-local.ps1 -ParseOnly
```

Add one-off exclusions (in addition to `.sonarlint/sonarlint.json`):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\sonar-local.ps1 -Exclude "**/Generated/**","**/*.g.cs"
```

Add one-off inclusions (in addition to `.sonarlint/sonarlint.json`):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\sonar-local.ps1 -Include "**/src/**"
```

Include non-Sonar diagnostics:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\sonar-local.ps1 -IncludeAllDiagnostics
```

Fail the process when issues are found (useful in automation):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\sonar-local.ps1 -FailOnIssues
```

### Output

- SARIF: `artifacts/sonar-local/*.sarif`
- JSON: `artifacts/sonar-local/issues.json`

Paths in `issues.json` are repo-relative and always use `/` separators.

### Configuration + Drift

The local report applies exclusions from:

- `.sonarlint/sonarlint.json` -> `analysisProperties.sonar.inclusions` (optional allow-list)
- `.sonarlint/sonarlint.json` -> `analysisProperties.sonar.exclusions`
- plus any `-Exclude` globs passed to the script

The script will warn if `sonar.exclusions` differs between `.sonarlint/sonarlint.json` and `Directory.Build.props`,
since that usually indicates local-vs-CI/server drift.

### Limitations

- This report is derived from SARIF output produced by `dotnet build` + Roslyn analyzers. It will not perfectly match
  server-side findings if the server uses different analyzer versions, rule settings, or Quality Profiles.

## `sonar-generate-suppressions.ps1`

Refresh local Sonar suppressions by updating `.editorconfig` from the local `issues.json`.

This is intended to deal with noisy false-positives (for example, reflection/DI-discovered code that static analysis
can't easily prove is used) without adding suppression attributes to each feature file.

This script reads its suppression recipes from `scripts/sonar-suppressions.json`, so you can just say "run suppressions"
and it will apply all configured rules without per-rule commands.

### What It Does

- Reads `artifacts/sonar-local/issues.json` produced by `sonar-local.ps1`.
- Applies the configured rules in `scripts/sonar-suppressions.json`.
- Updates one managed `.editorconfig` block per rule, using `dotnet_diagnostic.<RuleId>.severity = none`.

### Usage

1. Run the local analysis:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\sonar-local.ps1 -Path path\to\YourApp.csproj
```

2. Refresh suppressions (updates `.editorconfig` based on the latest `issues.json`):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\sonar-generate-suppressions.ps1
```

3. Rebuild / rerun `sonar-local.ps1` and confirm the noisy false positives are gone.

Optional: apply only a single rule from the config:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\sonar-generate-suppressions.ps1 -RuleId S1144
```

### Notes

- This script edits the repo (typically `.editorconfig`). It does not commit anything.
- `.editorconfig` suppressions apply anywhere Roslyn analyzers run (IDE, local builds, CI).
- Rule recipes live in `scripts/sonar-suppressions.json`. For each rule you can set:
  - `filePathRegex` to restrict scope (repo-relative forward-slash paths).
  - `expectedMessageRegex` + `allowedCapturedValues` to only suppress known false positives.
  - `skipFileIfUnexpected=true` to avoid suppressing files that contain unexpected findings for that rule.

## `stripe-webhook-bootstrap.ps1`

Bootstrap helper for local Stripe webhook development.

## `actions-local.ps1`

Run a `.gitea/workflows/*.yml` workflow locally using the same `act_runner` engine as Gitea Actions.

This is for iterating quickly on the workflow without pushing commits and waiting for the Actions UI.

### Setup

Create a local env file at repo root: `.env.actions.local` (gitignored).

It should include at least:

```env
TELERIK_USERNAME=...
TELERIK_PASSWORD=...
TELERIK_LICENSE=...   # contents of telerik-license.txt
```

### Usage

Run the PR CI workflow locally (defaults):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\actions-local.ps1
```

Run a different workflow/job:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\actions-local.ps1 -Workflow .gitea/workflows/your-workflow.yml -Event pull_request -Job test
```

## `pr-ci-local.ps1`

Fast local preflight for PR CI without running Gitea Actions. This is usually the quickest way to validate
that restore/build/tests will pass before pushing a PR.

It reads secrets from an env file (key=value). Default lookup:
1. `C:\Projects\kokenz-actions.env` (if present)
2. repo-root `.env.actions.local`

### Usage

Run Unit + Integration:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\pr-ci-local.ps1
```

Run Unit only:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\pr-ci-local.ps1 -SkipIntegration
```

## PR Preview runner env policy (`kokenz-actions.env`)

For the self-hosted preview flow, keep machine-specific values in:

- `C:\Projects\kokenz-actions.env`

Recommended split:

- Runner-local (host-specific):
  - `PREVIEW_BASE_HOST` (example: `sandbox.taile3318.ts.net`)
  - `PREVIEW_BIND_IP` (usually your Tailscale IP)
  - `PREVIEW_INTERNAL_HOST` (usually `host.docker.internal`)
- Repo Actions variable (shared behavior toggle):
  - `TAILSCALE_AUTOMATION=true`
- Repo Actions secrets:
  - shared credentials/tokens (Telerik, Stripe, PATs, etc)

Example:

```env
PREVIEW_BASE_HOST=sandbox.taile3318.ts.net
PREVIEW_BIND_IP=100.91.98.15
PREVIEW_INTERNAL_HOST=host.docker.internal
```

Notes:

- The `preview_tls` and cleanup scripts support `PREVIEW_BASE_HOST` omitted by auto-resolving from:
  - `tailscale status --json` -> `Self.DNSName`
- If `PREVIEW_BASE_HOST` is provided, scripts validate it matches the current runner DNS name and fail fast on mismatch.
- PR deploy prunes stale per-PR image tags on each push.
- PR close cleanup removes stack resources, PR image tags, and the Tailscale serve mapping for the stored preview port.
