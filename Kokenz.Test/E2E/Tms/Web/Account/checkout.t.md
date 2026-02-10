# Web / Account / Checkout
Tags: web, account, checkout, billing, e2e
Meta: owner = web, area = billing, feature = checkout

Notes:
- Some flows may redirect to `/profiles` to select a profile and establish a device session before continuing.

## S1 Happy Path
* C35 Paid plan checkout activates subscription and allows login
Tags: e2e, playwright, happy-path, p0
Meta: automation = Kokenz.Test.E2E.Web.Account.CheckoutSuccessTests.CheckoutSuccessActivatesAccessAndAllowsLogin
    * Register a new account with a paid plan
    * Continue to checkout and return to success page
    * Receive Stripe webhooks for checkout and subscription
    * Click continue to sign in
    * Land on /profiles to select/establish a device session
    * Select a profile (or auto-select if only 1 profile is available and no PIN is required)
    * Land on /app
