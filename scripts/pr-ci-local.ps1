<#
.SYNOPSIS
  Fast local preflight for the PR CI workflow (without running Gitea Actions).

.DESCRIPTION
  This runs the same dotnet commands as `.gitea/workflows/kokenz-pr-ci.yml`, but directly on
  your machine. It is much faster than `act_runner exec` on Windows (which may need to copy
  the whole repo into a job container).

  It reads secrets from an env file (key=value) so you don't have to paste secrets into the command line.

.PARAMETER EnvFile
  Path to an env file containing TELERIK_* values. Default: `C:\Projects\kokenz-actions.env` if present,
  otherwise repo-root `.env.actions.local`.

.PARAMETER SkipIntegration
  Skip integration tests.
#>

[CmdletBinding()]
param(
  [string] $EnvFile = "",
  [switch] $SkipIntegration,
  [switch] $Quiet
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

function Write-Step {
  param([Parameter(Mandatory=$true)][string] $Message)
  if (-not $Quiet) {
    Write-Host ""
    Write-Host "==> $Message"
  }
}

function Invoke-External {
  param(
    [Parameter(Mandatory=$true)][string] $Step,
    [Parameter(Mandatory=$true)][string] $File,
    [Parameter(Mandatory=$false)][string[]] $Args = @()
  )

  Write-Step $Step
  & $File @Args
  if ($LASTEXITCODE -ne 0) {
    throw "$Step failed (exit code $LASTEXITCODE)."
  }
}

function Read-DotEnvFile {
  param([Parameter(Mandatory=$true)][string] $Path)

  $vars = @{}
  foreach ($line in [System.IO.File]::ReadAllLines($Path)) {
    $t = $line.Trim()
    if ($t.Length -eq 0) { continue }
    if ($t.StartsWith("#")) { continue }
    $idx = $t.IndexOf("=")
    if ($idx -lt 1) { continue }
    $name = $t.Substring(0, $idx).Trim()
    $value = $t.Substring($idx + 1)
    $vars[$name] = $value
  }
  return $vars
}

$repoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")

$defaultEnv = "C:\\Projects\\kokenz-actions.env"
$envPath =
  if (-not [string]::IsNullOrWhiteSpace($EnvFile)) {
    if ([System.IO.Path]::IsPathRooted($EnvFile)) { $EnvFile } else { Join-Path $repoRoot $EnvFile }
  } elseif (Test-Path -LiteralPath $defaultEnv) {
    $defaultEnv
  } else {
    Join-Path $repoRoot ".env.actions.local"
  }

if (-not (Test-Path -LiteralPath $envPath)) {
  throw "Env file not found: $envPath"
}

$dotenv = Read-DotEnvFile -Path $envPath

foreach ($name in @("TELERIK_USERNAME","TELERIK_PASSWORD","TELERIK_LICENSE")) {
  if (-not $dotenv.ContainsKey($name) -or [string]::IsNullOrWhiteSpace($dotenv[$name])) {
    throw "Missing required env var in ${envPath}: $name"
  }
}

Write-Host "Repo:     $repoRoot"
Write-Host "Env file: $envPath"

$stopwatch = [System.Diagnostics.Stopwatch]::StartNew()
$currentStep = ""
$nugetConfigPath = ""
$licensePath = ""
$prevTelerikLicensePath = $env:TELERIK_LICENSE_PATH

Push-Location $repoRoot
try {
  try {
    # Write a temporary NuGet.config for this run so we don't persist Telerik credentials into your global config.
    $currentStep = "Generate temporary NuGet.config"
    Write-Step $currentStep
    $nugetConfigPath = Join-Path $env:TEMP ("kokenz-nuget-" + [Guid]::NewGuid().ToString("n") + ".config")
    $nugetConfigXml = @"
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
    <add key="telerik" value="https://nuget.telerik.com/v3/index.json" />
  </packageSources>
  <packageSourceCredentials>
    <telerik>
      <add key="Username" value="$([Security.SecurityElement]::Escape($dotenv["TELERIK_USERNAME"]))" />
      <add key="ClearTextPassword" value="$([Security.SecurityElement]::Escape($dotenv["TELERIK_PASSWORD"]))" />
    </telerik>
  </packageSourceCredentials>
</configuration>
"@
    [System.IO.File]::WriteAllText($nugetConfigPath, $nugetConfigXml)

    # Write the Telerik license to a temp file and point the build task at it.
    $currentStep = "Write Telerik license file"
    Write-Step $currentStep
    $licensePath = Join-Path $env:TEMP ("telerik-license-" + [Guid]::NewGuid().ToString("n") + ".txt")
    [System.IO.File]::WriteAllText($licensePath, $dotenv["TELERIK_LICENSE"])
    $env:TELERIK_LICENSE_PATH = $licensePath

    $projectPath = "Kokenz.Test/Kokenz.Test.csproj"

    $currentStep = "dotnet restore"
    Invoke-External -Step $currentStep -File "dotnet" -Args @("restore", $projectPath, "--configfile", $nugetConfigPath)

    $currentStep = "dotnet build (Debug)"
    Invoke-External -Step $currentStep -File "dotnet" -Args @("build", $projectPath, "--configuration", "Debug", "--no-restore")

    $currentStep = "dotnet test (Unit)"
    Invoke-External -Step $currentStep -File "dotnet" -Args @("test", $projectPath, "--configuration", "Debug", "--no-build", "--filter", "Category=Unit", "--verbosity", "normal")

    if (-not $SkipIntegration) {
      $currentStep = "docker availability check"
      Write-Step $currentStep
      docker info *> $null
      if ($LASTEXITCODE -ne 0) {
        throw "Docker is not available. Start Docker Desktop, or run with -SkipIntegration."
      }

      $currentStep = "dotnet test (Integration)"
      Invoke-External -Step $currentStep -File "dotnet" -Args @("test", $projectPath, "--configuration", "Debug", "--no-build", "--filter", "Category=Integration", "--verbosity", "normal")
    }

    $stopwatch.Stop()
    Write-Host ""
    Write-Host "PASS: PR CI preflight succeeded in $($stopwatch.Elapsed.ToString())."
  } catch {
    $stopwatch.Stop()
    Write-Host ""
    Write-Host "FAIL: $currentStep"
    Write-Host "Elapsed: $($stopwatch.Elapsed.ToString())"
    throw
  } finally {
    if (-not [string]::IsNullOrWhiteSpace($nugetConfigPath) -and (Test-Path -LiteralPath $nugetConfigPath)) {
      Remove-Item -LiteralPath $nugetConfigPath -Force -ErrorAction SilentlyContinue
    }
    if (-not [string]::IsNullOrWhiteSpace($licensePath) -and (Test-Path -LiteralPath $licensePath)) {
      Remove-Item -LiteralPath $licensePath -Force -ErrorAction SilentlyContinue
    }
    if ($null -eq $prevTelerikLicensePath) {
      Remove-Item Env:TELERIK_LICENSE_PATH -ErrorAction SilentlyContinue
    } else {
      $env:TELERIK_LICENSE_PATH = $prevTelerikLicensePath
    }
  }
} finally {
  Pop-Location
}
