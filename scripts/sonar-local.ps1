<#
.SYNOPSIS
  Run headless local code analysis using Roslyn analyzers and emit a JSON report.

.DESCRIPTION
  This script is intended to provide a machine-readable alternative to IDE-only
  SonarQube for IDE (SonarLint) issue lists. It works on any local branch.

  How it works:
  - Opts-in Sonar analyzers via Directory.Build.props (RunLocalSonarAnalyzers=true).
  - Uses Roslyn's /errorlog to emit SARIF files (SonarLocalReportDir=...).
  - Post-processes SARIF into a compact issues.json.
  - Applies sonar-style exclusions from .sonarlint/sonarlint.json (sonar.exclusions).

  Outputs are written under artifacts/sonar-local (gitignored).
#>

[CmdletBinding()]
param(
  # Solution/project path. If omitted, the script will look for a *.slnx or *.sln at repo root.
  [Parameter(Position = 0)]
  [string]$Path,

  [string]$Configuration = "Debug",

  # Output directory for SARIF + issues.json. Default: artifacts/sonar-local (repo root)
  [string]$OutDir,

  # Parse existing SARIF files in -OutDir without building.
  [switch]$ParseOnly,

  # Include non-Sonar diagnostics (CA*, ASP*, CS*, etc). Default: only Sonar rules (S####...).
  [switch]$IncludeAllDiagnostics,

  # One or more additional sonar-style glob patterns to include (in addition to sonar.inclusions).
  [string[]]$Include,

  # One or more additional sonar-style glob patterns to exclude (in addition to sonar.exclusions).
  [string[]]$Exclude,

  # Exit non-zero when issues are found (after a successful build).
  [switch]$FailOnIssues,

  # Don't run restore.
  [switch]$NoRestore,

  # Convenience mode: run analysis, refresh suppressions, then rebuild once so issues.json reflects updated .editorconfig.
  [switch]$UpdateSuppressions
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

function Convert-GlobToRegex {
  param([Parameter(Mandatory = $true)][string]$Glob)

  $g = $Glob.Trim()
  if ([string]::IsNullOrWhiteSpace($g)) { return $null }

  $g = $g -replace "\\", "/"

  # Convert sonar-style globs to a regex. We match against repo-relative forward-slash paths.
  # Supported:
  # - **  : any chars across directories
  # - **/ : zero or more directories
  # - *   : any chars within a single path segment
  # - ?   : single char within a path segment
  $sb = New-Object System.Text.StringBuilder
  [void]$sb.Append("^(?i:")

  for ($i = 0; $i -lt $g.Length; $i++) {
    $ch = $g[$i]

    if ($ch -eq "*") {
      if (($i + 1) -lt $g.Length -and $g[$i + 1] -eq "*") {
        # **
        $i++
        if (($i + 1) -lt $g.Length -and $g[$i + 1] -eq "/") {
          # **/
          $i++
          [void]$sb.Append("(?:.*/)?")
        } else {
          [void]$sb.Append(".*")
        }
      } else {
        [void]$sb.Append("[^/]*")
      }
      continue
    }

    if ($ch -eq "?") {
      [void]$sb.Append("[^/]")
      continue
    }

    [void]$sb.Append([Regex]::Escape([string]$ch))
  }

  [void]$sb.Append(")$")
  return $sb.ToString()
}

function Get-RepoRoot {
  return (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot "..")).Path
}

function Get-RelativeForwardSlashPath {
  param(
    [Parameter(Mandatory = $true)][string]$RootDir,
    [Parameter(Mandatory = $true)][string]$AbsolutePath
  )

  $root = (Resolve-Path -LiteralPath $RootDir).Path
  $root = $root.TrimEnd([IO.Path]::DirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar

  $abs = (Resolve-Path -LiteralPath $AbsolutePath).Path
  if (-not $abs.StartsWith($root, [StringComparison]::OrdinalIgnoreCase)) {
    throw "Path is not under root."
  }

  $rel = $abs.Substring($root.Length)
  return ($rel -replace "\\", "/")
}

function Try-UriToLocalPath {
  param([Parameter(Mandatory = $true)][string]$UriOrPath)

  if ($UriOrPath -match "^(?i)file:") {
    try { return ([Uri]$UriOrPath).LocalPath } catch { return $null }
  }

  # Already a local path
  return $UriOrPath
}

function Get-SonarExclusions {
  param(
    [Parameter(Mandatory = $true)][string]$RepoRoot,
    [string[]]$ExtraExclusions
  )

  $patterns = @()

  $sonarlintJson = Join-Path $RepoRoot ".sonarlint\\sonarlint.json"
  if (Test-Path $sonarlintJson) {
    try {
      $cfg = Get-Content -Raw -LiteralPath $sonarlintJson | ConvertFrom-Json
      $raw = $null
      $ap = $cfg.PSObject.Properties["analysisProperties"]
      if ($ap -and $ap.Value) {
        $p = $ap.Value.PSObject.Properties["sonar.exclusions"]
        if ($p) { $raw = $p.Value }
      }
      if (-not [string]::IsNullOrWhiteSpace($raw)) {
        $patterns += ($raw -split ",") | ForEach-Object { $_.Trim() } | Where-Object { $_ }
      }
    } catch {
      Write-Warning ("Failed to parse {0}: {1}" -f $sonarlintJson, $_.Exception.Message)
    }
  }

  if ($ExtraExclusions) {
    $patterns += $ExtraExclusions | ForEach-Object { $_.Trim() } | Where-Object { $_ }
  }

  return $patterns
}

function Get-SonarInclusions {
  param(
    [Parameter(Mandatory = $true)][string]$RepoRoot,
    [string[]]$ExtraInclusions
  )

  $patterns = @()

  $sonarlintJson = Join-Path $RepoRoot ".sonarlint\\sonarlint.json"
  if (Test-Path $sonarlintJson) {
    try {
      $cfg = Get-Content -Raw -LiteralPath $sonarlintJson | ConvertFrom-Json
      $raw = $null
      $ap = $cfg.PSObject.Properties["analysisProperties"]
      if ($ap -and $ap.Value) {
        $p = $ap.Value.PSObject.Properties["sonar.inclusions"]
        if ($p) { $raw = $p.Value }
      }
      if (-not [string]::IsNullOrWhiteSpace($raw)) {
        $patterns += ($raw -split ",") | ForEach-Object { $_.Trim() } | Where-Object { $_ }
      }
    } catch {
      Write-Warning ("Failed to parse {0}: {1}" -f $sonarlintJson, $_.Exception.Message)
    }
  }

  if ($ExtraInclusions) {
    $patterns += $ExtraInclusions | ForEach-Object { $_.Trim() } | Where-Object { $_ }
  }

  return $patterns
}

function Get-DirectoryBuildPropsSonarSetting {
  param(
    [Parameter(Mandatory = $true)][string]$RepoRoot,
    [Parameter(Mandatory = $true)][string]$Key
  )

  $propsPath = Join-Path $RepoRoot "Directory.Build.props"
  if (-not (Test-Path -LiteralPath $propsPath)) { return $null }

  try {
    [xml]$xml = Get-Content -Raw -LiteralPath $propsPath
  } catch {
    return $null
  }

  $node = $xml.SelectSingleNode("//SonarQubeSetting[@Include='$Key']/Value")
  if (-not $node) { return $null }

  $val = $node.InnerText
  if ([string]::IsNullOrWhiteSpace($val)) { return $null }
  return $val.Trim()
}

function Normalize-PatternList {
  param([string[]]$Patterns)

  if (-not $Patterns) { return @() }
  return $Patterns | ForEach-Object { $_.Trim() } | Where-Object { $_ } | Sort-Object -Unique
}

function Normalize-CommaSeparatedPatternList {
  param([string]$Raw)

  if ([string]::IsNullOrWhiteSpace($Raw)) { return @() }
  return Normalize-PatternList -Patterns (($Raw -split ",") | ForEach-Object { $_.Trim() } | Where-Object { $_ })
}

function Write-ExclusionDriftWarningIfNeeded {
  param(
    [Parameter(Mandatory = $true)][string]$RepoRoot
  )

  $sonarlintJson = Join-Path $RepoRoot ".sonarlint\\sonarlint.json"
  $sonarLintRaw = $null
  if (Test-Path -LiteralPath $sonarlintJson) {
    try {
      $cfg = Get-Content -Raw -LiteralPath $sonarlintJson | ConvertFrom-Json
      $sonarLintRaw = $cfg.analysisProperties."sonar.exclusions"
    } catch {
      $sonarLintRaw = $null
    }
  }

  $propsRaw = Get-DirectoryBuildPropsSonarSetting -RepoRoot $RepoRoot -Key "sonar.exclusions"

  # Nothing to compare.
  if ([string]::IsNullOrWhiteSpace($sonarLintRaw) -and [string]::IsNullOrWhiteSpace($propsRaw)) { return }

  $sonarLintPatterns = Normalize-CommaSeparatedPatternList -Raw $sonarLintRaw
  $propsPatterns = Normalize-CommaSeparatedPatternList -Raw $propsRaw

  $same =
    ($sonarLintPatterns.Count -eq $propsPatterns.Count) -and
    (-not (Compare-Object -ReferenceObject $sonarLintPatterns -DifferenceObject $propsPatterns))
  if ($same) { return }

  Write-Warning "Drift detected: sonar.exclusions differ between .sonarlint/sonarlint.json and Directory.Build.props."
  Write-Warning "Local report filtering uses .sonarlint/sonarlint.json."

  $onlyInSonarLint = $sonarLintPatterns | Where-Object { $_ -notin $propsPatterns }
  $onlyInProps = $propsPatterns | Where-Object { $_ -notin $sonarLintPatterns }

  if ($onlyInSonarLint) {
    Write-Warning ("Only in .sonarlint/sonarlint.json: {0}" -f ($onlyInSonarLint -join ", "))
  }
  if ($onlyInProps) {
    Write-Warning ("Only in Directory.Build.props: {0}" -f ($onlyInProps -join ", "))
  }
  Write-Warning "Keep them in sync to avoid CI/server vs local differences."
}

function New-ExclusionMatcher {
  param([string[]]$GlobPatterns)

  $regexes = @()
  foreach ($g in ($GlobPatterns | Where-Object { $_ })) {
    $re = Convert-GlobToRegex -Glob $g
    if ($re) { $regexes += [Regex]::new($re) }
  }

  return {
    param([string]$RelPathForwardSlash)
    foreach ($rx in $regexes) {
      if ($rx.IsMatch($RelPathForwardSlash)) { return $true }
    }
    return $false
  }.GetNewClosure()
}

function Find-DefaultSolution {
  param([Parameter(Mandatory = $true)][string]$RepoRoot)

  $slnx = Get-ChildItem -LiteralPath $RepoRoot -File -Filter "*.slnx" -ErrorAction SilentlyContinue | Select-Object -First 1
  if ($slnx) { return $slnx.FullName }

  $sln = Get-ChildItem -LiteralPath $RepoRoot -File -Filter "*.sln" -ErrorAction SilentlyContinue | Select-Object -First 1
  if ($sln) { return $sln.FullName }

  return $null
}

$repoRoot = Get-RepoRoot

if ([string]::IsNullOrWhiteSpace($OutDir)) {
  $OutDir = Join-Path $repoRoot "artifacts\\sonar-local"
}

New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
$outDirAbs = (Resolve-Path -LiteralPath $OutDir).Path

$originalFailOnIssues = $FailOnIssues
$didUpdateSuppressions = $false
$finalBuildExit = 0
$finalPayload = $null

if ($UpdateSuppressions) {
  # Don't fail early; we'll evaluate -FailOnIssues on the final pass.
  $FailOnIssues = $false
}

while ($true) {
  # Clean stale outputs (artifacts is gitignored).
  if (-not $ParseOnly) {
    Get-ChildItem -LiteralPath $outDirAbs -Filter "*.sarif" -File -ErrorAction SilentlyContinue | Remove-Item -Force -ErrorAction SilentlyContinue
  }
  Remove-Item -Force -ErrorAction SilentlyContinue (Join-Path $outDirAbs "issues.json")

  if ([string]::IsNullOrWhiteSpace($Path)) {
    $Path = Find-DefaultSolution -RepoRoot $repoRoot
    if (-not $Path) {
      throw "No solution found at repo root. Pass -Path <solution.slnx|solution.sln|project.csproj>."
    }
  } elseif (-not [IO.Path]::IsPathRooted($Path)) {
    $Path = Join-Path $repoRoot $Path
  }

  $null = Write-ExclusionDriftWarningIfNeeded -RepoRoot $repoRoot

  $includeGlobs = Get-SonarInclusions -RepoRoot $repoRoot -ExtraInclusions $Include
  $isIncluded = New-ExclusionMatcher -GlobPatterns $includeGlobs

  $excludeGlobs = Get-SonarExclusions -RepoRoot $repoRoot -ExtraExclusions $Exclude
  $isExcluded = New-ExclusionMatcher -GlobPatterns $excludeGlobs

  $buildExit = 0
  if (-not $ParseOnly) {
    if (-not $NoRestore) {
      # Restore separately so conditional analyzer PackageReferences are included in project.assets.json.
      # (dotnet build's implicit restore can report "up-to-date" and skip re-evaluation of conditional references.)
      $restoreArgs = @(
        "restore",
        $Path,
        "--force-evaluate",
        "-p:RestoreIgnoreFailedSources=true",
        "-p:RunLocalSonarAnalyzers=true"
      )

      Write-Host ("Running: dotnet {0}" -f ($restoreArgs -join " "))
      & dotnet @restoreArgs
      if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

      # We just restored.
      $NoRestore = $true
    }

    $dotnetArgs = @("build", $Path, "-c", $Configuration, "-v:m")
    if ($NoRestore) { $dotnetArgs += "--no-restore" }

    # Avoid hard failures on flaky/optional feeds; restore will still error if a required feed is down.
    $dotnetArgs += @(
      "-p:RestoreIgnoreFailedSources=true",
      "-p:RunLocalSonarAnalyzers=true",
      # Avoid locking collisions with a running app/IDE build by writing to a separate bin folder.
      '-p:BaseOutputPath=bin_build\',
      ("-p:SonarLocalReportDir={0}" -f $outDirAbs)
    )

    Write-Host ("Running: dotnet {0}" -f ($dotnetArgs -join " "))
    & dotnet @dotnetArgs
    $buildExit = $LASTEXITCODE
  }

  $sarifFiles = Get-ChildItem -LiteralPath $outDirAbs -Filter "*.sarif" -File -ErrorAction SilentlyContinue
  if (-not $sarifFiles -and -not $ParseOnly -and $buildExit -eq 0) {
    # MSBuild can decide everything is up-to-date and skip compilation; if so, the compiler never runs and no ErrorLog is written.
    # Force a rebuild once to ensure SARIF exists for post-processing.
    Write-Warning ("No SARIF files found in {0}. Forcing /t:Rebuild to generate SARIF..." -f $outDirAbs)

    $rebuildArgs = @("build", $Path, "-c", $Configuration, "-v:m", "--no-restore", "/t:Rebuild")
    $rebuildArgs += @(
      "-p:RestoreIgnoreFailedSources=true",
      "-p:RunLocalSonarAnalyzers=true",
      '-p:BaseOutputPath=bin_build\',
      ("-p:SonarLocalReportDir={0}" -f $outDirAbs)
    )

    Write-Host ("Running: dotnet {0}" -f ($rebuildArgs -join " "))
    & dotnet @rebuildArgs
    $buildExit = $LASTEXITCODE

    $sarifFiles = Get-ChildItem -LiteralPath $outDirAbs -Filter "*.sarif" -File -ErrorAction SilentlyContinue
  }

  if (-not $sarifFiles) {
    throw ("No SARIF files found in {0}. Run without -ParseOnly to generate SARIF." -f $outDirAbs)
  }
  $issues = New-Object System.Collections.Generic.List[object]

  foreach ($f in $sarifFiles) {
    $doc = $null
    try {
      $doc = Get-Content -Raw -LiteralPath $f.FullName | ConvertFrom-Json
    } catch {
      Write-Warning ("Skipping unreadable SARIF: {0} ({1})" -f $f.FullName, $_.Exception.Message)
      continue
    }

    foreach ($run in @($doc.runs)) {
      foreach ($r in @($run.results)) {
        $ruleId = $r.ruleId
        if ([string]::IsNullOrWhiteSpace($ruleId)) { continue }

        if (-not $IncludeAllDiagnostics) {
          if ($ruleId -notmatch '^S[0-9]+$') { continue }
        }

        $msg = $null
        if ($r.message -is [string]) { $msg = $r.message }
        elseif ($r.message -and $r.message.text) { $msg = $r.message.text }
        else { $msg = "" }

        $level = $r.level
        if ([string]::IsNullOrWhiteSpace($level)) { $level = "note" }

        $loc = $null
        if ($r.locations) { $loc = @($r.locations)[0] }
        if (-not $loc) { continue }

        $uri = $null
        $region = $null
        $physicalLocationProp = $loc.PSObject.Properties["physicalLocation"]
        $physicalLocation = if ($physicalLocationProp) { $physicalLocationProp.Value } else { $null }
        if ($physicalLocation) {
          $artifactLocationProp = $physicalLocation.PSObject.Properties["artifactLocation"]
          $artifactLocation = if ($artifactLocationProp) { $artifactLocationProp.Value } else { $null }
          if ($artifactLocation) {
            $uriProp = $artifactLocation.PSObject.Properties["uri"]
            if ($uriProp) { $uri = $uriProp.Value }

            $regionProp = $physicalLocation.PSObject.Properties["region"]
            if ($regionProp) { $region = $regionProp.Value }
          }
        }

        if ([string]::IsNullOrWhiteSpace($uri)) {
          $resultFileProp = $loc.PSObject.Properties["resultFile"]
          $resultFile = if ($resultFileProp) { $resultFileProp.Value } else { $null }
          if ($resultFile) {
            $uriProp = $resultFile.PSObject.Properties["uri"]
            if ($uriProp) { $uri = $uriProp.Value }

            $regionProp = $resultFile.PSObject.Properties["region"]
            if ($regionProp) { $region = $regionProp.Value }
          }
        }

        if ([string]::IsNullOrWhiteSpace($uri)) { continue }
        $absPath = Try-UriToLocalPath -UriOrPath $uri
        if ([string]::IsNullOrWhiteSpace($absPath)) { continue }

        # Only report files inside the repo.
        $rel = $null
        try {
          $rel = Get-RelativeForwardSlashPath -RootDir $repoRoot -AbsolutePath $absPath
        } catch {
          continue
        }

        if ([string]::IsNullOrWhiteSpace($rel)) { continue }
        if ($rel.StartsWith("..")) { continue }

        if ($includeGlobs -and $includeGlobs.Count -gt 0) {
          if (-not $isIncluded.Invoke($rel)) { continue }
        }

        if ($isExcluded.Invoke($rel)) { continue }

        $startLine = $null
        $startCol = $null
        $endLine = $null
        $endCol = $null
        if ($region) {
          $startLine = $region.startLine
          $startCol = $region.startColumn
          $endLine = $region.endLine
          $endCol = $region.endColumn
        }

        $issues.Add([pscustomobject]@{
          ruleId = $ruleId
          level = $level
          message = $msg
          file = $rel
          line = $startLine
          column = $startCol
          endLine = $endLine
          endColumn = $endCol
          sarif = $f.Name
        })
      }
    }
  }

  # Dedupe: multi-targeting can produce identical diagnostics across TFMs.
  $issuesDeduped =
    $issues |
    Group-Object { "{0}|{1}|{2}|{3}|{4}|{5}" -f $_.ruleId, $_.file, $_.line, $_.column, $_.message, $_.level } |
    ForEach-Object { $_.Group[0] } |
    Sort-Object ruleId, file, line, column, message, level

  $issuesDeduped =
    if ($null -eq $issuesDeduped) { @() }
    elseif ($issuesDeduped -is [System.Array]) { $issuesDeduped }
    else { @($issuesDeduped) }

  $issueCount = ($issuesDeduped | Measure-Object).Count

  $outJson = Join-Path $outDirAbs "issues.json"
  $payload = [pscustomobject]@{
    generatedAt = (Get-Date).ToString("o")
    path = (Get-RelativeForwardSlashPath -RootDir $repoRoot -AbsolutePath $Path)
    configuration = $Configuration
    includeAllDiagnostics = [bool]$IncludeAllDiagnostics
    inclusions = $includeGlobs
    exclusions = $excludeGlobs
    issueCount = $issueCount
    issues = $issuesDeduped
  }

  $payload | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $outJson -Encoding utf8

  Write-Host ("Wrote {0} issues to {1}" -f $payload.issueCount, $outJson)
  if ($payload.issueCount -gt 0) {
    Write-Host ""
    Write-Host "Top rules:"
    $payload.issues |
      Group-Object ruleId |
      Sort-Object Count -Descending |
      Select-Object -First 10 |
      ForEach-Object { Write-Host ("  {0,5}  {1}" -f $_.Count, $_.Name) }
  }

  $finalBuildExit = $buildExit
  $finalPayload = $payload

  if ($UpdateSuppressions -and -not $didUpdateSuppressions -and $finalBuildExit -eq 0) {
    $suppScript = Join-Path $PSScriptRoot "sonar-generate-suppressions.ps1"
    if (-not (Test-Path -LiteralPath $suppScript)) {
      throw "Suppression script not found at '$suppScript'."
    }

    Write-Host ""
    Write-Host "Refreshing suppressions..."
    & powershell -NoProfile -ExecutionPolicy Bypass -File $suppScript -RepoRoot $repoRoot -IssuesJson $outJson

    $didUpdateSuppressions = $true

    if ($ParseOnly) {
      Write-Warning "UpdateSuppressions was requested with -ParseOnly; suppressions were updated but no rebuild/rescan was performed."
      $FailOnIssues = $originalFailOnIssues
      break
    }

    # Second pass: rebuild so issues.json reflects updated .editorconfig.
    $ParseOnly = $false
    $NoRestore = $true
    $FailOnIssues = $originalFailOnIssues
    continue
  }

  break
}

if ($finalBuildExit -ne 0) {
  exit $finalBuildExit
}

if (-not $ParseOnly -and $FailOnIssues -and $finalPayload -and $finalPayload.issueCount -gt 0) {
  exit 1
}

exit 0
