param(
  [Parameter(Mandatory = $true)]
  [int]$Port,
  [string]$HostName = $env:PREVIEW_BASE_HOST
)

$ErrorActionPreference = "Stop"

$tailscale = Get-Command tailscale -ErrorAction SilentlyContinue
if (-not $tailscale) {
  throw "tailscale CLI not found on this runner. Install Tailscale on the host runner."
}

if ($Port -le 0) {
  throw "Invalid port value: $Port"
}

$status = tailscale serve status --json | ConvertFrom-Json
$nodeStatus = tailscale status --json | ConvertFrom-Json
$resolved = $null
if ($nodeStatus -and $nodeStatus.Self) {
  $resolved = $nodeStatus.Self.DNSName
}

if (-not [string]::IsNullOrWhiteSpace($resolved)) {
  $resolved = $resolved.TrimEnd('.')
}

if (-not [string]::IsNullOrWhiteSpace($HostName)) {
  $HostName = $HostName.Trim().TrimEnd('.')
}

if ([string]::IsNullOrWhiteSpace($HostName)) {
  if (-not [string]::IsNullOrWhiteSpace($resolved)) {
    $HostName = $resolved
    Write-Host "Resolved HostName from tailscale status: $HostName"
  }
}

if ([string]::IsNullOrWhiteSpace($HostName)) {
  throw "HostName must be provided (or PREVIEW_BASE_HOST must be set)."
}

$dnsMismatch = -not [string]::IsNullOrWhiteSpace($resolved) -and
               -not $HostName.Equals($resolved, [StringComparison]::OrdinalIgnoreCase)
if ($dnsMismatch) {
  throw "HostName '$HostName' does not match this node DNS name '$resolved'. Configure PREVIEW_BASE_HOST for this runner."
}

$key = "${HostName}:$Port"
$exists = $false

if ($status -and $status.Web) {
  $exists = $status.Web.PSObject.Properties.Name -contains $key
}

if (-not $exists) {
  Write-Host "No Tailscale serve mapping found for $key."
  exit 0
}

Write-Host "Removing Tailscale serve mapping for $key"
tailscale serve --https=$Port off | Out-Host

$status = tailscale serve status --json | ConvertFrom-Json
$stillExists = $false
if ($status -and $status.Web) {
  $stillExists = $status.Web.PSObject.Properties.Name -contains $key
}

if ($stillExists) {
  throw "Failed to remove Tailscale serve config for $key."
}
