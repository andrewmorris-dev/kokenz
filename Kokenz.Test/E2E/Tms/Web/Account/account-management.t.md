# Web / Account / Account Management
Tags: web, account, manage, e2e
Meta: owner = web, area = auth, feature = account-management

Notes:
- After authentication, you may be redirected to `/profiles` to select a profile and establish a device session before continuing.

## S1 Access Control
* C21 Account management requires authentication
Tags: e2e, playwright, security, p0
Meta: automation = Kokenz.Test.E2E.Web.Account.AccountManagementTests.ManageRequiresAuthentication
    * Navigate to /Account/Manage/Email without authentication
    * Redirect to /Account/Login with ReturnUrl

## S2 Navigation
* C30 Account management sidebar navigates to email page
Tags: e2e, playwright, p1
Meta: automation = Kokenz.Test.E2E.Web.Account.AccountManagementTests.ManageSidebarNavigatesToEmailPage
    * Register and sign in
    * If prompted, select a profile on /profiles
    * Click Email in the manage sidebar
    * Land on /Account/Manage/Email

## S3 Profile
* C22 Update profile phone number
Tags: e2e, playwright, p0
Meta: automation = Kokenz.Test.E2E.Web.Account.AccountManagementTests.ProfileUpdatePersistsPhoneNumber
    * Register and sign in
    * Update phone number on /Account/Manage
    * See success status
    * Refresh and confirm value persists

## S4 Password
* C23 Change password with current password
Tags: e2e, playwright, p0
Meta: automation = Kokenz.Test.E2E.Web.Account.AccountManagementTests.ChangePasswordWithCurrentPassword
    * Register and sign in
    * Navigate to /Account/Manage/ChangePassword
    * Submit old and new password
    * See success status
    * Sign out and sign in with new password

## S5 Email
* C24 Change email with confirmation link
Tags: e2e, playwright, p0
Meta: automation = Kokenz.Test.E2E.Web.Account.AccountManagementTests.ChangeEmailWithConfirmation
    * Register and sign in
    * Submit a new email on /Account/Manage/Email
    * See confirmation message
    * Confirm email change link
    * Sign in with new email

## S6 Personal Data
* C25 Delete account with password confirmation
Tags: e2e, playwright, p0
Meta: automation = Kokenz.Test.E2E.Web.Account.AccountManagementTests.DeleteAccountRemovesCredentials
    * Register and sign in
    * Navigate to /Account/Manage/DeletePersonalData
    * Submit password and confirm deletion
    * Redirect to login and original credentials no longer work
* C26 Download personal data
Tags: e2e, playwright, p1
Meta: automation = Kokenz.Test.E2E.Web.Account.AccountManagementTests.DownloadPersonalDataExportsJson
    * Register and sign in
    * Navigate to /Account/Manage/PersonalData
    * Download JSON export
    * Verify email appears in export

## S7 External Logins
* C27 Link an external login to an existing account
Tags: e2e, playwright, p1
Meta: automation = Kokenz.Test.E2E.Web.Account.AccountManagementTests.LinkExternalLoginAddsProvider
    * Register and sign in
    * Trigger external login link callback
    * See success status
* C28 Remove a linked external login
Tags: e2e, playwright, p1
Meta: automation = Kokenz.Test.E2E.Web.Account.AccountManagementTests.RemoveExternalLoginRemovesProvider
    * Register and sign in
    * Link external login
    * Remove linked login
    * See success status
* C29 Set a local password for external-only account
Tags: e2e, playwright, p1
Meta: automation = Kokenz.Test.E2E.Web.Account.AccountManagementTests.SetPasswordForExternalOnlyAccount
    * Create account via external login
    * Navigate to /Account/Manage/SetPassword
    * Set password and see success status
    * Sign out and sign in with email/password
