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

if ($exists) {
  Write-Host "Tailscale serve already configured for $key."
  exit 0
}

Write-Host "Configuring Tailscale serve for $key -> http://127.0.0.1:$Port"
tailscale serve --bg --yes --https=$Port $Port | Out-Host

$status = tailscale serve status --json | ConvertFrom-Json
$verified = $false
if ($status -and $status.Web) {
  $verified = $status.Web.PSObject.Properties.Name -contains $key
}

if (-not $verified) {
  throw "Failed to verify Tailscale serve config for $key."
}
