<#
.SYNOPSIS
  Refresh local Sonar (Roslyn) suppressions by updating .editorconfig blocks from artifacts/sonar-local/issues.json.

.DESCRIPTION
  This script is the "run suppressions" step.

  It:
  - Reads artifacts/sonar-local/issues.json produced by scripts/sonar-local.ps1
  - Applies suppression recipes from scripts/sonar-suppressions.json
  - Updates (or creates) one managed .editorconfig block per rule:
      # BEGIN: Sonar S1144 suppressions (generated)
      ...
      # END: Sonar S1144 suppressions (generated)

  Add new rules by editing scripts/sonar-suppressions.json. This lets you refresh suppressions
  without having to run per-rule commands.

.NOTES
  - This edits the repo (typically .editorconfig). It never commits.
  - Prefer .editorconfig suppressions for S* rules; SuppressMessage-based GlobalSuppressions is not reliable for SonarAnalyzer.
#>

[CmdletBinding()]
param(
  [string]$RepoRoot,

  # issues.json produced by scripts/sonar-local.ps1
  [string]$IssuesJson,

  # Suppression configuration file. Default: scripts/sonar-suppressions.json
  [string]$Config,

  # .editorconfig to update. If omitted, uses config.editorconfigPath (default: .editorconfig at repo root).
  [string]$EditorConfigOutFile,

  # Optional: apply only a single rule from the config (e.g. "S1144").
  [string]$RuleId
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

function Get-DefaultRepoRoot {
  return (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot "..")).Path
}

function Resolve-RepoRelativePath {
  param(
    [Parameter(Mandatory = $true)][string]$RepoRoot,
    [Parameter(Mandatory = $true)][string]$Path
  )

  if ([string]::IsNullOrWhiteSpace($Path)) { return $null }
  if ([IO.Path]::IsPathRooted($Path)) { return (Resolve-Path -LiteralPath $Path).Path }

  $candidate = Join-Path $RepoRoot $Path
  if (Test-Path -LiteralPath $candidate) { return (Resolve-Path -LiteralPath $candidate).Path }

  $candidate = Join-Path $PSScriptRoot $Path
  if (Test-Path -LiteralPath $candidate) { return (Resolve-Path -LiteralPath $candidate).Path }

  # Fall back to repo-root relative, even if it doesn't exist yet (e.g., .editorconfig).
  return (Join-Path $RepoRoot $Path)
}

function Set-OrReplace-BlockInFile {
  param(
    [Parameter(Mandatory = $true)][string]$Path,
    [Parameter(Mandatory = $true)][string]$BeginMarker,
    [Parameter(Mandatory = $true)][string]$EndMarker,
    [Parameter(Mandatory = $true)][AllowEmptyString()][string[]]$BlockLines
  )

  $lines = @()
  if (Test-Path -LiteralPath $Path) {
    $lines = Get-Content -LiteralPath $Path
  }

  $beginIdx = -1
  $endIdx = -1
  for ($i = 0; $i -lt $lines.Count; $i++) {
    if ($lines[$i] -eq $BeginMarker) { $beginIdx = $i; break }
  }
  for ($i = 0; $i -lt $lines.Count; $i++) {
    if ($lines[$i] -eq $EndMarker) { $endIdx = $i; break }
  }

  $newLines = New-Object System.Collections.Generic.List[string]
  if ($beginIdx -ge 0 -and $endIdx -ge 0 -and $endIdx -ge $beginIdx) {
    if ($beginIdx -gt 0) { $newLines.AddRange([string[]]$lines[0..($beginIdx - 1)]) }
    $newLines.AddRange($BlockLines)
    if ($endIdx -lt ($lines.Count - 1)) { $newLines.AddRange([string[]]$lines[($endIdx + 1)..($lines.Count - 1)]) }
  } else {
    if ($lines.Count -gt 0) { $newLines.AddRange([string[]]$lines) }
    if ($newLines.Count -gt 0 -and -not [string]::IsNullOrWhiteSpace($newLines[-1])) { $newLines.Add("") | Out-Null }
    $newLines.AddRange($BlockLines)
  }

  $dir = Split-Path -Parent $Path
  if ($dir -and -not (Test-Path -LiteralPath $dir)) { New-Item -ItemType Directory -Path $dir | Out-Null }

  $newLines | Set-Content -LiteralPath $Path -Encoding ASCII
}

function Get-StringArray {
  param([object]$Value)

  if ($null -eq $Value) { return @() }
  if ($Value -is [string]) { return @($Value) }
  if ($Value -is [System.Array]) { return @($Value | ForEach-Object { [string]$_ }) }
  return @([string]$Value)
}

function Get-ExistingFilesFromEditorConfigBlock {
  param(
    [Parameter(Mandatory = $true)][string]$EditorConfigPath,
    [Parameter(Mandatory = $true)][string]$BeginMarker,
    [Parameter(Mandatory = $true)][string]$EndMarker
  )

  if (-not (Test-Path -LiteralPath $EditorConfigPath)) { return @() }

  $lines = Get-Content -LiteralPath $EditorConfigPath
  $beginIdx = -1
  $endIdx = -1

  for ($i = 0; $i -lt $lines.Count; $i++) {
    if ($lines[$i] -eq $BeginMarker) { $beginIdx = $i; break }
  }
  if ($beginIdx -lt 0) { return @() }

  for ($i = $beginIdx + 1; $i -lt $lines.Count; $i++) {
    if ($lines[$i] -eq $EndMarker) { $endIdx = $i; break }
  }
  if ($endIdx -lt 0) { return @() }

  $files = New-Object "System.Collections.Generic.List[string]"
  for ($i = $beginIdx + 1; $i -lt $endIdx; $i++) {
    $line = $lines[$i].Trim()
    if ($line -match '^\[(.+)\]$') {
      $files.Add($Matches[1]) | Out-Null
    }
  }

  return $files.ToArray()
}

if (-not $RepoRoot) { $RepoRoot = Get-DefaultRepoRoot }
$RepoRoot = (Resolve-Path -LiteralPath $RepoRoot).Path

if (-not $Config) { $Config = Join-Path $PSScriptRoot "sonar-suppressions.json" }
$configPath = Resolve-RepoRelativePath -RepoRoot $RepoRoot -Path $Config
if (-not (Test-Path -LiteralPath $configPath)) {
  throw "Suppression config not found at '$configPath'."
}

$cfg = Get-Content -Raw -LiteralPath $configPath | ConvertFrom-Json
if (-not $cfg) { throw "Failed to parse suppression config: $configPath" }

$rules = @($cfg.rules)
if (-not $rules -or $rules.Count -eq 0) {
  throw "No rules found in suppression config: $configPath"
}

if ($RuleId) {
  $rules = @($rules | Where-Object { $_.ruleId -eq $RuleId })
  if (-not $rules -or $rules.Count -eq 0) {
    throw "Rule '$RuleId' not found in suppression config: $configPath"
  }
}

if (-not $IssuesJson) { $IssuesJson = Join-Path $RepoRoot "artifacts\\sonar-local\\issues.json" }
$issuesPath = Resolve-RepoRelativePath -RepoRoot $RepoRoot -Path $IssuesJson
if (-not (Test-Path -LiteralPath $issuesPath)) {
  throw "issues.json not found at '$issuesPath'. Run scripts/sonar-local.ps1 first."
}

if (-not $EditorConfigOutFile) {
  $EditorConfigOutFile = if ($cfg.PSObject.Properties["editorconfigPath"]) { [string]$cfg.editorconfigPath } else { ".editorconfig" }
}
$editorConfigPath = Resolve-RepoRelativePath -RepoRoot $RepoRoot -Path $EditorConfigOutFile

$issuesDoc = Get-Content -Raw -LiteralPath $issuesPath | ConvertFrom-Json
$issues = @($issuesDoc.issues)

foreach ($rule in $rules) {
  $rid = [string]$rule.ruleId
  if ([string]::IsNullOrWhiteSpace($rid)) { continue }

  $desc = $null
  if ($rule.PSObject.Properties["description"]) { $desc = [string]$rule.description }

  $filePathRegex = $null
  if ($rule.PSObject.Properties["filePathRegex"]) { $filePathRegex = [string]$rule.filePathRegex }

  $expectedMessageRegex = $null
  if ($rule.PSObject.Properties["expectedMessageRegex"]) { $expectedMessageRegex = [string]$rule.expectedMessageRegex }

  $expectedCaptureGroup = 1
  if ($rule.PSObject.Properties["expectedCaptureGroup"]) {
    try { $expectedCaptureGroup = [int]$rule.expectedCaptureGroup } catch { $expectedCaptureGroup = 1 }
  }

  $allowedCapturedValues = @()
  if ($rule.PSObject.Properties["allowedCapturedValues"]) {
    $allowedCapturedValues = Get-StringArray -Value $rule.allowedCapturedValues
  }

  if ($allowedCapturedValues.Count -gt 0 -and [string]::IsNullOrWhiteSpace($expectedMessageRegex)) {
    throw "Rule '$rid' has allowedCapturedValues but no expectedMessageRegex (config: $configPath)."
  }

  $skipFileIfUnexpected = $true
  if ($rule.PSObject.Properties["skipFileIfUnexpected"]) {
    $skipFileIfUnexpected = [bool]$rule.skipFileIfUnexpected
  }

  $expectedFiles = New-Object "System.Collections.Generic.SortedSet[string]"
  $unexpectedByFile = @{}

  foreach ($issue in $issues) {
    if ($issue.ruleId -ne $rid) { continue }
    if (-not $issue.file) { continue }

    $file = [string]$issue.file
    if ([string]::IsNullOrWhiteSpace($file)) { continue }
    if ($filePathRegex -and ($file -notmatch $filePathRegex)) { continue }

    $msg = [string]$issue.message

    $isExpected = $true
    if (-not [string]::IsNullOrWhiteSpace($expectedMessageRegex)) {
      if ($msg -match $expectedMessageRegex) {
        if ($allowedCapturedValues.Count -gt 0) {
          $cap = $null
          try { $cap = $Matches[$expectedCaptureGroup] } catch { $cap = $null }
          if ([string]::IsNullOrWhiteSpace($cap)) {
            $isExpected = $false
          } elseif ($allowedCapturedValues -notcontains $cap) {
            $isExpected = $false
          }
        }
      } else {
        $isExpected = $false
      }
    }

    if ($isExpected) {
      [void]$expectedFiles.Add($file)
    } else {
      if (-not $unexpectedByFile.ContainsKey($file)) { $unexpectedByFile[$file] = New-Object "System.Collections.Generic.List[string]" }
      $unexpectedByFile[$file].Add($msg) | Out-Null
    }
  }

  $filesForEditorConfig = New-Object "System.Collections.Generic.SortedSet[string]"
  $skippedFiles = New-Object "System.Collections.Generic.List[string]"

  foreach ($f in $expectedFiles) {
    if ($skipFileIfUnexpected -and $unexpectedByFile.ContainsKey($f)) {
      $skippedFiles.Add($f) | Out-Null
      continue
    }
    [void]$filesForEditorConfig.Add($f)
  }

  $begin = "# BEGIN: Sonar $rid suppressions (generated)"
  $end = "# END: Sonar $rid suppressions (generated)"

  # IMPORTANT: Suppressed issues do not appear in issues.json. To keep suppressions stable,
  # merge newly-discovered suppressions with the existing block entries instead of replacing from scratch.
  $existing = Get-ExistingFilesFromEditorConfigBlock -EditorConfigPath $editorConfigPath -BeginMarker $begin -EndMarker $end
  $merged = New-Object "System.Collections.Generic.SortedSet[string]"

  foreach ($f in $existing) {
    if ([string]::IsNullOrWhiteSpace($f)) { continue }
    if ($filePathRegex -and ($f -notmatch $filePathRegex)) { continue }

    $abs = Join-Path $RepoRoot ($f -replace "/", "\\")
    if (-not (Test-Path -LiteralPath $abs)) { continue }

    [void]$merged.Add($f)
  }
  foreach ($f in $filesForEditorConfig) { [void]$merged.Add($f) }

  $block = New-Object System.Collections.Generic.List[string]
  $block.Add($begin) | Out-Null
  $block.Add("# Generated by scripts/sonar-generate-suppressions.ps1") | Out-Null
  $block.Add("# Source: $($issuesPath -replace '\\','/')") | Out-Null
  $block.Add("# Config: $($configPath -replace '\\','/')") | Out-Null
  if (-not [string]::IsNullOrWhiteSpace($desc)) {
    $block.Add("# $desc") | Out-Null
  }
  $block.Add("") | Out-Null

  foreach ($f in $merged) {
    $block.Add("[$f]") | Out-Null
    $block.Add("dotnet_diagnostic.$rid.severity = none") | Out-Null
    $block.Add("") | Out-Null
  }

  $block.Add($end) | Out-Null

  Set-OrReplace-BlockInFile -Path $editorConfigPath -BeginMarker $begin -EndMarker $end -BlockLines $block.ToArray()

  Write-Host ("Updated {0}: {1} file(s) suppressed for {2}." -f $editorConfigPath, $merged.Count, $rid)

  if ($skippedFiles.Count -gt 0) {
    Write-Warning ("{0}: skipped {1} file(s) due to unexpected findings; suppressions were not applied to those files." -f $rid, $skippedFiles.Count)
    Write-Verbose ("{0}: skipped files: {1}" -f $rid, ($skippedFiles.ToArray() -join ", "))
  }

  if (-not $skipFileIfUnexpected -and $unexpectedByFile.Count -gt 0) {
    Write-Warning ("{0}: {1} file(s) had unexpected findings, but skipFileIfUnexpected=false so suppressions may hide real issues." -f $rid, $unexpectedByFile.Count)
  }
}
