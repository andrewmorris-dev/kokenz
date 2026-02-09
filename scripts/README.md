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

Skip restore:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\sonar-local.ps1 -NoRestore
```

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

Generate a centralized `GlobalSuppressions*.cs` file (assembly-level suppressions) from the local `issues.json`.

This is primarily intended to deal with noisy false-positives like `S1144` (unused members/types) for patterns that are
intentionally discovered via reflection/DI registration, without adding suppression attributes to each feature file.

Note: for Sonar's `S*` rules, the Roslyn analyzer does not currently appear to honor `SuppressMessage`-based suppressions
reliably. The effective approach is to generate `.editorconfig` rule severity overrides (`dotnet_diagnostic.*.severity`),
which Roslyn analyzers do honor.

### What It Does

- Reads `artifacts/sonar-local/issues.json` produced by `sonar-local.ps1`.
- Finds in-scope issues that match a convention (by default: `S1144` for types named `Endpoint`/`Handler`/`Validator`
  under `**/Modules/**/App/**`).
- Optionally emits a C# file containing `[assembly: SuppressMessage(...)]` attributes targeting the specific symbols.
- Optionally updates an `.editorconfig` block to disable the rule for the in-scope files.

### Usage

1. Run the local analysis:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\sonar-local.ps1 -Path path\to\YourApp.csproj
```

2. Recommended: generate `.editorconfig` suppressions (works with Roslyn analyzers):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\sonar-generate-suppressions.ps1 `
  -EditorConfigOutFile .\.editorconfig
```

3. Optional: generate a C# `GlobalSuppressions*.cs` file (must be compiled into the target assembly):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\sonar-generate-suppressions.ps1 `
  -OutFile path\to\YourApp\GlobalSuppressions.S1144.g.cs
```

4. Rebuild / rerun `sonar-local.ps1` and confirm the noisy false positives are gone.

### Notes

- Suppressions are per-assembly. If the solution has multiple projects producing issues, generate one suppression file per project.
- This script is conservative by default and will intentionally skip any in-scope `S1144` issues that do not match the convention,
  so you don't accidentally blanket-ignore real unused code.

## `stripe-webhook-bootstrap.ps1`

Bootstrap helper for local Stripe webhook development.
