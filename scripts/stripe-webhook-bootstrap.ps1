[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$WebhookUrl,

    [string]$StripeApiKey = $env:STRIPE_API_KEY,

    [string]$EnvironmentName = "staging",

    [string]$Description,

    [string[]]$Events = @(
        "checkout.session.completed",
        "customer.subscription.created",
        "customer.subscription.updated",
        "customer.subscription.deleted"
    ),

    [switch]$UpdateExisting,

    [string]$KeyVaultName,

    [string]$KeyVaultSecretName = "Billing--Stripe--WebhookSecret"
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

if ([string]::IsNullOrWhiteSpace($StripeApiKey))
{
    throw "Stripe API key is required. Set -StripeApiKey or STRIPE_API_KEY."
}

if ([string]::IsNullOrWhiteSpace($WebhookUrl))
{
    throw "WebhookUrl is required."
}

if ([string]::IsNullOrWhiteSpace($Description))
{
    $Description = "Kokenz $EnvironmentName webhook: signup checkout + subscription lifecycle."
}

function Invoke-StripeApi
{
    param(
        [Parameter(Mandatory = $true)]
        [string]$Method,

        [Parameter(Mandatory = $true)]
        [string]$Uri,

        [hashtable]$Body
    )

    $headers = @{
        Authorization = "Bearer $StripeApiKey"
    }

    if ($Body)
    {
        return Invoke-RestMethod -Method $Method -Uri $Uri -Headers $headers -Body $Body -ContentType "application/x-www-form-urlencoded"
    }

    return Invoke-RestMethod -Method $Method -Uri $Uri -Headers $headers
}

$list = Invoke-StripeApi -Method "GET" -Uri "https://api.stripe.com/v1/webhook_endpoints?limit=100"
$existing = $list.data | Where-Object { $_.url -eq $WebhookUrl } | Select-Object -First 1

if ($null -ne $existing)
{
    $existingEvents = @($existing.enabled_events)
    $hasWildcard = $existingEvents -contains "*"
    $missingEvents = @()
    if (-not $hasWildcard)
    {
        $missingEvents = $Events | Where-Object { $existingEvents -notcontains $_ }
    }

    if ($UpdateExisting -and $missingEvents.Count -gt 0)
    {
        $updateBody = @{
            description = $Description
            "enabled_events[]" = $Events
        }

        $updated = Invoke-StripeApi -Method "POST" -Uri "https://api.stripe.com/v1/webhook_endpoints/$($existing.id)" -Body $updateBody
        Write-Host "Updated existing webhook endpoint: $($updated.id)"
    }
    else
    {
        Write-Host "Webhook endpoint already exists: $($existing.id)"
    }

    Write-Host "Stripe does not return the signing secret for existing endpoints. Use the stored secret or recreate the endpoint to rotate it."
    return
}

$createBody = @{
    url = $WebhookUrl
    description = $Description
    "enabled_events[]" = $Events
}

$created = Invoke-StripeApi -Method "POST" -Uri "https://api.stripe.com/v1/webhook_endpoints" -Body $createBody

if ([string]::IsNullOrWhiteSpace($created.secret))
{
    Write-Warning "Stripe did not return a webhook secret. Check the response in case the API changed."
    return
}

Write-Host "Webhook endpoint created: $($created.id)"
Write-Host "Signing secret: $($created.secret)"

if (-not [string]::IsNullOrWhiteSpace($KeyVaultName))
{
    if (-not (Get-Command "az" -ErrorAction SilentlyContinue))
    {
        throw "Azure CLI (az) is required to write to Key Vault. Install it or omit -KeyVaultName."
    }

    $vaultResult = az keyvault secret set `
        --vault-name $KeyVaultName `
        --name $KeyVaultSecretName `
        --value $created.secret `
        --output none

    if ($LASTEXITCODE -ne 0)
    {
        throw "Failed to write the webhook secret to Key Vault '$KeyVaultName'."
    }

    Write-Host "Stored webhook secret in Key Vault '$KeyVaultName' as '$KeyVaultSecretName'."
}
