# Web / Profiles
Tags: web, profiles, device-session, pin, e2e
Meta: owner = web, area = auth, feature = profiles

## S1 Happy Path
* C36 New user can create a parent profile and select it (ReturnUrl honored)
Tags: e2e, playwright, happy-path, p0
Meta: automation = Kokenz.Test.E2E.Web.Profiles.ProfilesSelectionTests.NewUserCanCreateAndSelectParentProfile_ReturnUrlHonored
    * Register a new account with ReturnUrl=/pricing
    * Land on /profiles
    * Create a parent profile
    * Set parent PIN via reset flow
    * Select the parent profile with PIN
    * Land on /pricing

## S2 Error Handling
* C37 Invalid PIN shows error and stays on /profiles
Tags: e2e, playwright, p0
Meta: automation = Kokenz.Test.E2E.Web.Profiles.ProfilesSelectionTests.InvalidPinShowsErrorAndStaysOnProfiles
    * Register and create/select a parent profile (PIN set)
    * Navigate to /profiles
    * Enter an invalid PIN
    * See error messaging and remain on /profiles

* C38 Parent profile locks after max PIN failures
Tags: e2e, playwright, security, p1
Meta: automation = Kokenz.Test.E2E.Web.Profiles.ProfilesSelectionTests.ParentProfileLocksAfterMaxPinFailures
    * Register and create/select a parent profile (PIN set)
    * Navigate to /profiles
    * Enter invalid PIN until locked
    * See PIN locked messaging

