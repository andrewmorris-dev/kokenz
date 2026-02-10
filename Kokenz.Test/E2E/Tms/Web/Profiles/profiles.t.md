# Web / Profiles
Tags: web, profiles, device-session, pin, e2e
Meta: owner = web, area = auth, feature = profiles

## S1 Happy Path
* C36 New user lands on /profiles after signup and can select a profile (ReturnUrl honored)
Tags: e2e, playwright, happy-path, p0
Meta: automation = Kokenz.Test.E2E.Web.Profiles.ProfilesSelectionTests.NewUserCanCreateAndSelectParentProfile_ReturnUrlHonored
    * Register a new account with ReturnUrl=/pricing
    * Land on /profiles
    * Select a profile (or auto-select if only 1 profile is available and no PIN is required)
    * Land on /pricing

* C39 Single default profile is auto-selected and redirects to /app
Tags: e2e, playwright, happy-path, p0
Meta: automation = Kokenz.Test.E2E.Web.Profiles.ProfilesSelectionTests.SingleDefaultProfileAutoSelectsAndRedirectsToApp
    * Register a new account with ReturnUrl=/app
    * Land on /profiles
    * If only one selectable profile exists (no PIN), it is auto-selected without user input
    * Land on /app

* C40 Parent can add a profile from /profiles after selection
Tags: e2e, playwright, happy-path, p1
Meta: automation = Kokenz.Test.E2E.Web.Profiles.ProfilesSelectionTests.ParentCanAddChildProfileFromProfilesPage
    * Register a new account and select/auto-select the default parent profile
    * Navigate back to /profiles
    * See an Add profile action
    * Create a child profile
    * See the child profile in the list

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
