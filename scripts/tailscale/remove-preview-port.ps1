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

if ([string]::IsNullOrWhiteSpace($HostName)) {
  throw "HostName must be provided (or PREVIEW_BASE_HOST must be set)."
}

$status = tailscale serve status --json | ConvertFrom-Json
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
