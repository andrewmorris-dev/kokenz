# Web / Account / Social Login
Tags: web, account, auth, social-login, e2e
Meta: owner = web, area = auth, feature = social-login

## S1 Happy Path
* C17 Social login creates a new account
Tags: e2e, playwright, happy-path, p0
Meta: automation = Kokenz.Test.E2E.Web.Account.SocialLoginTests.SocialLoginCreatesAccount
    * Start external login (test provider)
    * Complete external login with email
    * Land on /Account/Manage
* C18 Social login signs in an existing linked account
Tags: e2e, playwright, happy-path, p0
Meta: automation = Kokenz.Test.E2E.Web.Account.SocialLoginTests.SocialLoginSignsInExistingUser
    * Create account via external login
    * Logout
    * Start external login again
    * Land on /Account/Manage

## S2 Redirect Behavior
* C19 Social login honors ReturnUrl
Tags: e2e, playwright, p1
Meta: automation = Kokenz.Test.E2E.Web.Account.SocialLoginTests.SocialLoginHonorsReturnUrl
    * Start external login with ReturnUrl=/pricing
    * Complete external login
    * Land on /pricing

## S3 Email Handling
* C20 External login without email claim requires manual entry
Tags: e2e, playwright, p1
Meta: automation = Kokenz.Test.E2E.Web.Account.SocialLoginTests.ExternalLoginWithoutEmailClaimPromptsForEmail
    * Start external login without email claim
    * Email field is empty
    * Enter email and complete sign-in
    * Land on /Account/Manage
