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
