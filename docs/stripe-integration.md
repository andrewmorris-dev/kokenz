# Stripe Integration Notes

## Overview
- Webhook endpoint: `https://<host>/api/billing/webhooks/stripe`.
- Required events (current implementation):
  - `checkout.session.completed`
  - `customer.subscription.created`
  - `customer.subscription.updated`
  - `customer.subscription.deleted`

## Local development and test runs
### Fast path (no signature verification)
- In `Development` and `Testing`, the app accepts Stripe webhooks even if `Billing:Stripe:WebhookSecret` is empty.
- This keeps local setup friction low and avoids chasing `whsec_...` secrets on every run.
- The app logs a warning once at startup when verification is skipped.

### Verified path (Stripe CLI)
1) Start Stripe CLI forwarding:
   ```powershell
   stripe listen --forward-to https://localhost:7085/api/billing/webhooks/stripe
   ```
2) Copy the `whsec_...` from the CLI output and set it:
   ```powershell
   $env:Billing__Stripe__WebhookSecret="whsec_..."
   ```
3) Run the app with Aspire as usual.

Notes:
- Stripe CLI generates a new `whsec_...` each time it starts.
- This flow is intended for local verification only; do not use it for staging/prod.

## Staging and production (Stripe API bootstrap)
Use the Stripe API to create the webhook endpoint and capture the signing secret once.

Example (staging):
```powershell
.\scripts\stripe-webhook-bootstrap.ps1 `
  -WebhookUrl "https://stage.kokenz.com/api/billing/webhooks/stripe" `
  -StripeApiKey $env:STRIPE_TEST_KEY `
  -EnvironmentName "staging" `
  -UpdateExisting
```

Example (production):
```powershell
.\scripts\stripe-webhook-bootstrap.ps1 `
  -WebhookUrl "https://kokenz.com/api/billing/webhooks/stripe" `
  -StripeApiKey $env:STRIPE_LIVE_KEY `
  -EnvironmentName "production" `
  -UpdateExisting
```

Important:
- The Stripe API only returns the signing secret when the endpoint is created.
- If the endpoint already exists, the secret must come from your secret store (or recreate the endpoint to rotate it).
- The app fails fast in non-development environments if `Billing:Stripe:WebhookSecret` is not configured.

## Proposed enhancements (staging/production hardening)
### Pulumi (IaC)
- Manage webhook endpoints as code to avoid manual dashboard clicks.
- Track URL + enabled events in source control and apply changes predictably.
- Optionally run in CI/CD as a one-time bootstrap step per environment.

### Azure Key Vault
- Store `Billing--Stripe--WebhookSecret` and `Billing--Stripe--SecretKey` in Key Vault.
- Use managed identity and Key Vault references to inject secrets at runtime.
- Benefits: no secrets in appsettings, easier rotation, consistent staging/prod setup.
