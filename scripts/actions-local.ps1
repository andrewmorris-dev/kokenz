<#
.SYNOPSIS
  Run a Gitea Actions workflow locally using the same act-runner engine.

.DESCRIPTION
  This is the fastest way to iterate on `.gitea/workflows/*.yml` without pushing commits
  and waiting on the Gitea UI.

  Notes:
  - This validates workflow logic (YAML, steps, actions, container environment, docker socket usage).
  - It does NOT validate whether Gitea server-side secret scoping/inheritance is configured correctly.

.PARAMETER Workflow
  Path to the workflow file (repo-relative).

.PARAMETER Event
  The event name to simulate (e.g. pull_request, push, release).

.PARAMETER Job
  The job id to run from the workflow.

.PARAMETER EnvFile
  Host path to an env file. Default: repo-root `.env.actions.local` (gitignored).

.PARAMETER Image
  The runner image to use (should match your runner labels). Default: ubuntu-latest runner image.
#>

[CmdletBinding()]
param(
  [string] $Workflow = ".gitea/workflows/kokenz-pr-ci.yml",
  [string] $Event = "pull_request",
  [string] $Job = "test",
  [string] $EnvFile = ".env.actions.local",
  [string] $Image = "docker.gitea.com/runner-images:ubuntu-latest",
  [switch] $ActDebug,
  [switch] $NoStaging,
  [string] $StagingDir = "",
  [switch] $IncludeGitDir
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$repoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
$workflowPath = Join-Path $repoRoot $Workflow
$envFilePath =
  if ([System.IO.Path]::IsPathRooted($EnvFile)) { $EnvFile }
  else { Join-Path $repoRoot $EnvFile }

if (-not (Test-Path -LiteralPath $workflowPath)) {
  throw "Workflow not found: $workflowPath"
}

if (-not (Test-Path -LiteralPath $envFilePath)) {
  throw @"
Env file not found: $envFilePath

Create it with (values are examples):
  TELERIK_USERNAME=...
  TELERIK_PASSWORD=...
  TELERIK_LICENSE=...   (contents of telerik-license.txt)

This file is ignored by git via `.gitignore` (pattern `.env.*`).
"@
}

$workdirHostPath = $repoRoot
if (-not $NoStaging) {
  $repoName = Split-Path -Leaf $repoRoot
  $stagingRoot =
    if ([string]::IsNullOrWhiteSpace($StagingDir)) { Join-Path $env:TEMP "gitea-actions-local-$repoName" }
    elseif ([System.IO.Path]::IsPathRooted($StagingDir)) { $StagingDir }
    else { Join-Path $repoRoot $StagingDir }

  New-Item -ItemType Directory -Force -Path $stagingRoot | Out-Null

  # Keep staging minimal: it drastically speeds up `act_runner exec` on Windows (docker cp is slow),
  # while still reflecting uncommitted changes in the working tree.
  $excludeDirs = @(
    ".git",
    ".idea",
    ".vs",
    ".joplin-cache",
    ".sonarqube",
    "artifacts",
    "node_modules",
    "bin",
    "obj",
    "TestResults",
    "publish",
    "out",
    "dist"
  )
  if ($IncludeGitDir) {
    $excludeDirs = $excludeDirs | Where-Object { $_ -ne ".git" }
  }

  $robocopyArgs = @(
    "$repoRoot",
    "$stagingRoot",
    "/MIR",
    "/NFL", "/NDL", "/NP", "/NJH", "/NJS", "/NC", "/NS"
  )
  if ($excludeDirs.Count -gt 0) {
    # Exclude directories by name anywhere within the tree (faster + prevents large copies of bin/obj/.git).
    $robocopyArgs += "/XD"
    $robocopyArgs += $excludeDirs
  }

  & robocopy @robocopyArgs | Out-Null
  if ($LASTEXITCODE -gt 7) {
    throw "robocopy failed with exit code $LASTEXITCODE"
  }

  $workdirHostPath = Resolve-Path $stagingRoot
}

$dockerArgs = @(
  "run", "--rm",
  "--env-file", $envFilePath,
  "-v", "${workdirHostPath}:/workspace",
  "-w", "/workspace",
  # Needed for Aspire integration tests / anything that shells out to Docker.
  "-v", "/var/run/docker.sock:/var/run/docker.sock",
  "--entrypoint", "act_runner",
  "gitea/act_runner:0.2.13",
  "exec",
  "-E", $Event,
  "-W", $Workflow,
  "-j", $Job,
  "-i", $Image,
  # Make env values available as `secrets.*` in the workflow.
  "-s", "TELERIK_USERNAME",
  "-s", "TELERIK_PASSWORD",
  "-s", "TELERIK_LICENSE",
  "-s", "KOKENZ_POSTGRES_PASSWORD"
)

if ($ActDebug) {
  $dockerArgs += "-d"
}

Write-Host "Repo:     $repoRoot"
Write-Host "Workdir:  $workdirHostPath"
Write-Host "Workflow: $Workflow"
Write-Host "Event:    $Event"
Write-Host "Job:      $Job"
Write-Host "Image:    $Image"
Write-Host "Env file: $envFilePath"

docker @dockerArgs
