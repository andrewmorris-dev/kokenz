# Web / Account / Register
Tags: web, account, auth, register, e2e
Meta: owner = web, area = auth, feature = register

Notes:
- After authentication, you may be redirected to `/profiles` (or `/app/profiles`) to select a profile and establish a device session before continuing.

## S1 Plan Selection
* C34 Plan selector updates selection and interval
Tags: e2e, playwright, p1
Meta: automation = Kokenz.Test.E2E.Web.Account.RegisterPlanSelectorTests.PlanSelectorUpdatesSelectionAndInterval
    * Navigate to /Account/Register
    * Select a plan
    * Toggle monthly/annual when available
    * Verify the plan selection inputs update

