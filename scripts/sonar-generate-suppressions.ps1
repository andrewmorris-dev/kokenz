<#
.SYNOPSIS
  Generate assembly-level suppressions (GlobalSuppressions) from artifacts/sonar-local/issues.json.

.DESCRIPTION
  This script is a pragmatic way to suppress known false positives (especially S1144)
  without "peppering" feature files with attributes/pragma directives.

  It reads the JSON produced by scripts/sonar-local.ps1 and emits a single C# file
  containing [assembly: SuppressMessage(...)] attributes targeting specific symbols.

  Notes:
  - Suppressions are per-assembly: the output file must live under (or be included by)
    the project that contains the flagged types.
  - The default behavior is conservative: it only suppresses S1144 for nested types
    named Endpoint/Handler/Validator under **/Modules/**/App/**.
#>

[CmdletBinding()]
param(
  [string]$RepoRoot,

  # Path to issues.json produced by scripts/sonar-local.ps1
  [string]$IssuesJson,

  # Output C# file to generate (must be compiled into the target assembly).
  # NOTE: SonarAnalyzer currently does not appear to honor SuppressMessage-based global suppressions for S* rules.
  # Prefer -EditorConfigOutFile for an effective (Roslyn-supported) suppression mechanism.
  [string]$OutFile,

  # Optional: update/create an .editorconfig block that disables the rule for the in-scope files.
  # This is the recommended path for Roslyn analyzers (including SonarAnalyzer).
  [string]$EditorConfigOutFile,

  # The rule to generate suppressions for.
  [string]$RuleId = "S1144",

  # Only suppress these type names (convention-based).
  [string[]]$TypeNames = @("Endpoint", "Handler", "Validator"),

  # Restrict suppressions to files under this path pattern (repo-relative, forward-slash).
  # This is intentionally narrow; widen only if you're confident.
  [string]$FilePathRegex = "/Modules/.+/App/.+\.cs$",

  [string]$Justification = "Discovered via reflection/DI registration."
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

function Get-DefaultRepoRoot {
  return (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot "..")).Path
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

function Get-NamespaceFromFileText {
  param([Parameter(Mandatory = $true)][string]$Text)

  # File-scoped namespace: namespace X.Y.Z;
  if ($Text -match "(?m)^\s*namespace\s+([A-Za-z0-9_.]+)\s*;") { return $Matches[1] }

  # Block namespace: namespace X.Y.Z {
  if ($Text -match "(?m)^\s*namespace\s+([A-Za-z0-9_.]+)\s*\{") { return $Matches[1] }

  return $null
}

function Get-OuterTypeNameFromFileText {
  param(
    [Parameter(Mandatory = $true)][string]$Text,
    [string]$PreferredName
  )

  # Heuristic: prefer matching the file name (common convention), otherwise take the least-indented type declaration.
  $pattern = "(?m)^(?<indent>\s*)(?:\[[^\]]+\]\s*)*(?:(?:public|internal|private|protected)\s+)*(?:(?:sealed|static|abstract|partial)\s+)*" +
    "(?<kind>class|record|struct|interface)\s+(?<name>[A-Za-z_][A-Za-z0-9_]*)\b"

  $matches = [regex]::Matches($Text, $pattern)
  if (-not $matches -or $matches.Count -eq 0) { return $null }

  if ($PreferredName) {
    foreach ($m in $matches) {
      if ($m.Groups["name"].Value -eq $PreferredName) { return $PreferredName }
    }
  }

  $best = $null
  $bestIndent = [int]::MaxValue
  foreach ($m in $matches) {
    $indent = $m.Groups["indent"].Value.Length
    if ($indent -lt $bestIndent) { $bestIndent = $indent; $best = $m }
  }

  if (-not $best) { return $null }
  return $best.Groups["name"].Value
}

if (-not $RepoRoot) { $RepoRoot = Get-DefaultRepoRoot }
$RepoRoot = (Resolve-Path -LiteralPath $RepoRoot).Path

if (-not $IssuesJson) { $IssuesJson = Join-Path $RepoRoot "artifacts\sonar-local\issues.json" }
if (-not (Test-Path -LiteralPath $IssuesJson)) {
  throw "issues.json not found at '$IssuesJson'. Run scripts/sonar-local.ps1 first."
}

if ([string]::IsNullOrWhiteSpace($OutFile) -and [string]::IsNullOrWhiteSpace($EditorConfigOutFile)) {
  throw "Provide -OutFile and/or -EditorConfigOutFile."
}

$issues = (Get-Content -Raw -LiteralPath $IssuesJson | ConvertFrom-Json).issues
if (-not $issues) { throw "No issues found in '$IssuesJson'." }

$targets = New-Object "System.Collections.Generic.SortedSet[string]"
$expectedFiles = New-Object "System.Collections.Generic.SortedSet[string]"
$unexpectedByFile = @{}

foreach ($issue in $issues) {
  if ($issue.ruleId -ne $RuleId) { continue }
  if (-not $issue.file) { continue }

  $file = [string]$issue.file
  if ($file -notmatch $FilePathRegex) { continue }
  if ($file -notmatch '\.cs$') { continue }

  # Only handle "unused class 'X'." style diagnostics.
  if ($issue.message -notmatch "(?i)\bclass\s+'([^']+)'") {
    if (-not $unexpectedByFile.ContainsKey($file)) { $unexpectedByFile[$file] = @() }
    $unexpectedByFile[$file] += $issue.message
    continue
  }

  $inner = $Matches[1]
  if ($TypeNames -notcontains $inner) {
    if (-not $unexpectedByFile.ContainsKey($file)) { $unexpectedByFile[$file] = @() }
    $unexpectedByFile[$file] += $issue.message
    continue
  }

  [void]$expectedFiles.Add($file)

  $abs = Join-Path $RepoRoot ($file -replace "/", "\\")
  if (-not (Test-Path -LiteralPath $abs)) {
    Write-Warning "Skipping missing file: $file"
    continue
  }

  $text = Get-Content -Raw -LiteralPath $abs
  $ns = Get-NamespaceFromFileText -Text $text
  if (-not $ns) {
    Write-Warning "Skipping (no namespace found): $file"
    continue
  }

  $preferredOuter = [IO.Path]::GetFileNameWithoutExtension($file)
  $outer = Get-OuterTypeNameFromFileText -Text $text -PreferredName $preferredOuter
  if (-not $outer) {
    Write-Warning "Skipping (no containing type found): $file"
    continue
  }

  $target = if ($outer -eq $inner) { "~T:$ns.$inner" } else { "~T:$ns.$outer+$inner" }
  [void]$targets.Add($target)
}

$checkId = "${RuleId}:Unused private types or members should be removed"

$filesForEditorConfig = New-Object "System.Collections.Generic.SortedSet[string]"
foreach ($f in $expectedFiles) {
  if (-not $unexpectedByFile.ContainsKey($f)) { [void]$filesForEditorConfig.Add($f) }
}

if ($OutFile) {
  $outLines = New-Object System.Collections.Generic.List[string]
  $outLines.Add("// <auto-generated/>") | Out-Null
  $outLines.Add("using System.Diagnostics.CodeAnalysis;") | Out-Null
  $outLines.Add("") | Out-Null
  $outLines.Add("// Generated by scripts/sonar-generate-suppressions.ps1 from: $($IssuesJson -replace '\\','/')") | Out-Null
  $outLines.Add("// NOTE: Keep this file in the project that contains the suppressed symbols (assembly-level suppressions).") | Out-Null
  $outLines.Add("// NOTE: SonarAnalyzer may ignore SuppressMessage-based suppressions for S* rules; prefer .editorconfig where possible.") | Out-Null
  $outLines.Add("") | Out-Null

  foreach ($t in $targets) {
    $outLines.Add("[assembly: SuppressMessage(""SonarAnalyzer.CSharp"", ""$checkId"", Justification = ""$Justification"", Scope = ""type"", Target = ""$t"")]") | Out-Null
  }

  $outDir = Split-Path -Parent $OutFile
  if ($outDir -and -not (Test-Path -LiteralPath $outDir)) {
    New-Item -ItemType Directory -Path $outDir | Out-Null
  }

  $outLines | Set-Content -LiteralPath $OutFile -Encoding ASCII
  Write-Host ("Wrote {0} suppressions to {1}" -f $targets.Count, $OutFile)
}

if ($EditorConfigOutFile) {
  $begin = "# BEGIN: Sonar $RuleId suppressions (generated)"
  $end = "# END: Sonar $RuleId suppressions (generated)"

  $block = New-Object System.Collections.Generic.List[string]
  $block.Add($begin) | Out-Null
  $block.Add("# Generated by scripts/sonar-generate-suppressions.ps1 from: $($IssuesJson -replace '\\','/')") | Out-Null
  $block.Add("# Disables $RuleId in specific files to reduce reflection/DI false positives.") | Out-Null
  $block.Add("") | Out-Null

  foreach ($f in $filesForEditorConfig) {
    $block.Add("[$f]") | Out-Null
    $block.Add("dotnet_diagnostic.$RuleId.severity = none") | Out-Null
    $block.Add("") | Out-Null
  }

  $block.Add($end) | Out-Null

  Set-OrReplace-BlockInFile -Path $EditorConfigOutFile -BeginMarker $begin -EndMarker $end -BlockLines $block.ToArray()
  Write-Host ("Updated {0} with {1} file-level suppressions." -f $EditorConfigOutFile, $filesForEditorConfig.Count)

  if ($unexpectedByFile.Count -gt 0) {
    Write-Warning ("Skipped {0} file(s) from .editorconfig suppression because they had unexpected '{1}' findings (not matching the convention filter)." -f $unexpectedByFile.Count, $RuleId)
  }
}
