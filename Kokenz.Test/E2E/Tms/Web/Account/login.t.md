# Web / Account / Login
Tags: web, account, auth, login, e2e
Meta: owner = web, area = auth, feature = login

Notes:
- After authentication, you may be redirected to `/profiles` (or `/app/profiles`) to select a profile and establish a device session before continuing.

## S1 Happy Path
* C1 Register, sign out, and sign back in (email/password)
Tags: e2e, playwright, happy-path, p0
Meta: automation = Kokenz.Test.E2E.Web.Account.LoginTests.UserCanRegisterThenLogin
    * Navigate to /Account/Register
    * Enter email, password, confirm password
    * Submit registration
    * Land on /Account/Manage (after selecting a profile on /profiles if prompted)
    * Logout
    * Login with same credentials
    * Land on /Account/Manage (after selecting a profile on /profiles if prompted)
* C2 Sign in with existing user (email/password)
Tags: e2e, playwright, p0
Meta: automation = Kokenz.Test.E2E.Web.Account.LoginTests.UserCanLoginWithExistingUser
    * Ensure an existing user exists
    * Navigate to /Account/Login
    * Enter existing email and password
    * Submit login
    * Land on /Account/Manage (after selecting a profile on /profiles if prompted)
* C3 ReturnUrl is honored after login
Tags: e2e, playwright, p0
Meta: automation = Kokenz.Test.E2E.Web.Account.LoginTests.ReturnUrlIsHonoredAfterLogin
    * Navigate to /Account/Login with ReturnUrl=/pricing
    * Sign in
    * If prompted, select a profile on /profiles
    * Land on /pricing
* C4 Invalid password shows error and stays unauthenticated
Tags: e2e, playwright, p0
Meta: automation = Kokenz.Test.E2E.Web.Account.LoginTests.InvalidPasswordShowsError
    * Navigate to /Account/Login
    * Enter valid email and invalid password
    * Submit login
    * See error message
    * Remain on /Account/Login
* C5 Unknown email shows error and stays unauthenticated
Tags: e2e, playwright, p0
Meta: automation = Kokenz.Test.E2E.Web.Account.LoginTests.UnknownEmailShowsError
    * Navigate to /Account/Login
    * Enter unknown email and password
    * Submit login
    * See error message
    * Remain on /Account/Login
* C6 Remember-me persists session
Tags: e2e, playwright, p1
Meta: automation = Kokenz.Test.E2E.Web.Account.LoginTests.RememberMePersistsSession
    * Navigate to /Account/Login
    * Enter valid credentials and enable remember-me
    * Submit login
    * Restart the browser
    * Confirm user is still authenticated
* C7 Email case-insensitive login
Tags: e2e, playwright, p1
Meta: automation = Kokenz.Test.E2E.Web.Account.LoginTests.EmailLoginIsCaseInsensitive
    * Navigate to /Account/Login
    * Enter email with mixed casing and valid password
    * Submit login
    * Land on /Account/Manage
* C8 Passkey login success
Tags: e2e, playwright, passkey, p2
Meta: automation = todo
Notes: TODO - passkey support not configured; requires WebAuthn setup in Playwright.
    * Navigate to /Account/Login
    * Trigger passkey login
    * Complete passkey flow
    * Land on /Account/Manage
