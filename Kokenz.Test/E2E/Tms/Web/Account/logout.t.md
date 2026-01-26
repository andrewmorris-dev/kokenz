# Web / Account / Logout
Tags: web, account, auth, logout, e2e
Meta: owner = web, area = auth, feature = logout

## S1 Happy Path
* C9 Logout from authenticated session
Tags: e2e, playwright, happy-path, p0
Meta: automation = Kokenz.Test.E2E.Web.Account.LogoutTests.UserCanLogout
    * Register a new user
    * Submit logout
    * Land on /Account/Login

* C10 Protected pages require login after logout
Tags: e2e, playwright, p0
Meta: automation = Kokenz.Test.E2E.Web.Account.LogoutTests.LogoutBlocksProtectedPage
    * Register a new user
    * Logout
    * Navigate to /Account/Manage
    * Redirected to /Account/Login

## S2 Redirect Behavior
* C11 Logout honors ReturnUrl
Tags: e2e, playwright, p1
Meta: automation = Kokenz.Test.E2E.Web.Account.LogoutTests.LogoutHonorsReturnUrl
    * Register a new user
    * Submit logout with ReturnUrl=/pricing
    * Land on /pricing
