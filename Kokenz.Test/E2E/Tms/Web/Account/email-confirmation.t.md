# Web / Account / Email Confirmation
Tags: web, account, auth, email, e2e
Meta: owner = web, area = auth, feature = email-confirmation

Notes:
- After authentication, you may be redirected to `/profiles` to select a profile and establish a device session before continuing.

## S1 Resend Confirmation
* C31 Resend confirmation shows success status
Tags: e2e, playwright, p1
Meta: automation = Kokenz.Test.E2E.Web.Account.EmailConfirmationTests.ResendEmailConfirmationShowsSuccessMessage
    * Navigate to /Account/ResendEmailConfirmation
    * Submit email address
    * See success status message

## S2 Register Confirmation
* C32 Register confirmation page prompts to check email
Tags: e2e, playwright, p1
Meta: automation = Kokenz.Test.E2E.Web.Account.EmailConfirmationTests.RegisterConfirmationShowsCheckEmailMessage
    * Register and sign out
    * Navigate to /Account/RegisterConfirmation?email=...
    * See check-email messaging

## S3 Manage Email Verification
* C33 Manage email verification request shows success status
Tags: e2e, playwright, p1
Meta: automation = Kokenz.Test.E2E.Web.Account.EmailConfirmationTests.ManageEmailSendVerificationShowsSuccessMessage
    * Register and sign in
    * Navigate to /Account/Manage/Email
    * Send verification email
    * See success status message
