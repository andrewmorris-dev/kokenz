# Web / Account / Password Reset
Tags: web, account, auth, password-reset, e2e
Meta: owner = web, area = auth, feature = password-reset

Notes:
- After authentication, you may be redirected to `/profiles` to select a profile and establish a device session before continuing.

## S1 Happy Path
* C12 Request password reset for confirmed user
Tags: e2e, playwright, happy-path, p0
Meta: automation = Kokenz.Test.E2E.Web.Account.PasswordResetTests.RequestResetForConfirmedUser
    * Register a new user
    * Confirm email (test helper)
    * Request password reset
    * Land on /Account/ForgotPasswordConfirmation
* C13 Reset password with valid token
Tags: e2e, playwright, happy-path, p0
Meta: automation = Kokenz.Test.E2E.Web.Account.PasswordResetTests.ResetPasswordWithValidToken
    * Register a new user
    * Confirm email (test helper)
    * Generate reset token (test helper)
    * Reset password with new password
    * Land on /Account/ResetPasswordConfirmation
    * Login with new password (and select a profile on /profiles if prompted)

## S2 Error Handling
* C14 Invalid reset token shows error
Tags: e2e, playwright, p0
Meta: automation = Kokenz.Test.E2E.Web.Account.PasswordResetTests.InvalidResetTokenShowsError
    * Navigate to /Account/ResetPassword with invalid code
    * See error message
    * Remain on reset password page
* C15 Missing reset token redirects to invalid reset page
Tags: e2e, playwright, p1
Meta: automation = Kokenz.Test.E2E.Web.Account.PasswordResetTests.MissingResetTokenRedirects
    * Navigate to /Account/ResetPassword without code
    * Redirect to /Account/InvalidPasswordReset
* C16 Unknown email does not reveal account status
Tags: e2e, playwright, p1
Meta: automation = Kokenz.Test.E2E.Web.Account.PasswordResetTests.UnknownEmailStillShowsConfirmation
    * Request reset for unknown email
    * Land on /Account/ForgotPasswordConfirmation
