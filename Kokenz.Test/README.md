# Kokenz.Test

## Stripe sandbox integration tests
- Requires `Billing:Stripe:SecretKey` in user secrets or environment.
- Optional lookup key prefix: `Billing:Stripe:LookupKeyPrefix`.
- Optional lookup key controls: `Billing:Stripe:LookupKeyIncludeCurrency`, `Billing:Stripe:LookupKeyIncludeAmount`.
- Optional Stripe price activation sync: `Billing:Stripe:SyncPriceActiveState=false` (keeps Stripe prices active when plan prices are deactivated).
- Cleanup toggle:
  - `Billing:Stripe:TestCleanup=true` (config) or `STRIPE_TEST_CLEANUP=true` (env) to deactivate created Stripe prices/products after tests.
  - Defaults to `false` to allow inspecting created data locally.
  - `CI=true` also enables cleanup by default.
