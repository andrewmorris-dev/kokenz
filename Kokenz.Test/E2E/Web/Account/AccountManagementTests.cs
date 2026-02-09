using System.IO;
using Kokenz.Test;
using Kokenz.Test.E2E.Infrastructure;
using Kokenz.Test.E2E.Shared;
using Microsoft.Playwright;

namespace Kokenz.Test.E2E.Web.Account;

[Collection(PlaywrightCollection.CollectionName)]
public class AccountManagementTests
{
    private const string TestProvider = "TestExternal";
    private readonly PlaywrightAppFixture _fixture;

    public AccountManagementTests(PlaywrightAppFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.E2E)]
    [Trait(TraitName.TmsCase, "C21")]
    public async Task ManageRequiresAuthentication()
    {
        var baseUrl = _fixture.BaseUri.ToString().TrimEnd('/');

        using var playwright = await Microsoft.Playwright.Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = true
        });
        var context = await browser.NewContextAsync(new BrowserNewContextOptions
        {
            IgnoreHTTPSErrors = true
        });
        var page = await context.NewPageAsync();

        await E2EWaiters.NavigateAndWaitForAppReadyAsync(page, $"{baseUrl}/Account/Manage/Email");
        await page.WaitForURLAsync("**/Account/Login**");
        page.Url.ShouldContain("/Account/Login");
        page.Url.ShouldContain("returnUrl=");
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.E2E)]
    [Trait(TraitName.TmsCase, "C30")]
    public async Task ManageSidebarNavigatesToEmailPage()
    {
        var baseUrl = _fixture.BaseUri.ToString().TrimEnd('/');
        var email = $"playwright-{Guid.NewGuid():N}@kokenz.local";
        const string password = "Test123$";

        using var playwright = await Microsoft.Playwright.Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = true
        });
        var context = await browser.NewContextAsync(new BrowserNewContextOptions
        {
            IgnoreHTTPSErrors = true,
            ViewportSize = new ViewportSize
            {
                Width = 1280,
                Height = 720
            }
        });
        var page = await context.NewPageAsync();

        await AuthSteps.RegisterAsync(page, baseUrl, email, password);

        var nav = page.Locator(".account-shell ul.list-style-02");
        await nav.WaitForAsync();
        await nav.Locator("a:has-text(\"Email\")").ClickAsync();

        await page.WaitForURLAsync("**/Account/Manage/Email**");
        await page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);
        await page.Locator("h3:has-text(\"Manage email\")").WaitForAsync();
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.E2E)]
    [Trait(TraitName.TmsCase, "C22")]
    public async Task ProfileUpdatePersistsPhoneNumber()
    {
        var baseUrl = _fixture.BaseUri.ToString().TrimEnd('/');
        var email = $"playwright-{Guid.NewGuid():N}@kokenz.local";
        const string password = "Test123$";
        const string phoneNumber = "555-555-0101";

        using var playwright = await Microsoft.Playwright.Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = true
        });
        var context = await browser.NewContextAsync(new BrowserNewContextOptions
        {
            IgnoreHTTPSErrors = true
        });
        var page = await context.NewPageAsync();

        await AuthSteps.RegisterAsync(page, baseUrl, email, password);

        await E2EWaiters.NavigateAndWaitForAppReadyAsync(page, $"{baseUrl}/Account/Manage");
        await page.FillAsync("input[id='Input.PhoneNumber']", phoneNumber);
        await page.ClickAsync("form:has(input[id='Input.PhoneNumber']) button[type=submit]");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var updateError = page.Locator(".alert.alert-danger");
        if (await updateError.CountAsync() > 0)
        {
            var updateErrorText = await updateError.InnerTextAsync();
            throw new InvalidOperationException($"Profile update failed: {updateErrorText}");
        }

        await page.ReloadAsync(new PageReloadOptions
        {
            WaitUntil = WaitUntilState.DOMContentLoaded
        });

        var verifyContext = await browser.NewContextAsync(new BrowserNewContextOptions
        {
            IgnoreHTTPSErrors = true
        });
        var verifyPage = await verifyContext.NewPageAsync();
        await AuthSteps.LoginAsync(verifyPage, baseUrl, email, password);
        await E2EWaiters.NavigateAndWaitForAppReadyAsync(verifyPage, $"{baseUrl}/Account/Manage");
        var persistedPhone = await verifyPage.InputValueAsync("input[id='Input.PhoneNumber']");
        persistedPhone.ShouldBe(phoneNumber);
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.E2E)]
    [Trait(TraitName.TmsCase, "C23")]
    public async Task ChangePasswordWithCurrentPassword()
    {
        var baseUrl = _fixture.BaseUri.ToString().TrimEnd('/');
        var email = $"playwright-{Guid.NewGuid():N}@kokenz.local";
        const string password = "Test123$";
        const string newPassword = "NewTest123$";

        using var playwright = await Microsoft.Playwright.Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = true
        });
        var context = await browser.NewContextAsync(new BrowserNewContextOptions
        {
            IgnoreHTTPSErrors = true
        });
        var page = await context.NewPageAsync();

        await AuthSteps.RegisterAsync(page, baseUrl, email, password);

        await E2EWaiters.NavigateAndWaitForAppReadyAsync(page, $"{baseUrl}/Account/Manage/ChangePassword");
        await page.FillAsync("input[id='Input.OldPassword']", password);
        await page.FillAsync("input[id='Input.NewPassword']", newPassword);
        await page.FillAsync("input[id='Input.ConfirmPassword']", newPassword);
        await page.ClickAsync("form:has(input[id='Input.ConfirmPassword']) button[type=submit]");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var changePasswordError = page.Locator(".alert.alert-danger");
        if (await changePasswordError.CountAsync() > 0)
        {
            var changePasswordErrorText = await changePasswordError.InnerTextAsync();
            throw new InvalidOperationException($"Change password failed: {changePasswordErrorText}");
        }

        var verifyContext = await browser.NewContextAsync(new BrowserNewContextOptions
        {
            IgnoreHTTPSErrors = true
        });
        var verifyPage = await verifyContext.NewPageAsync();
        await AuthSteps.LoginAsync(verifyPage, baseUrl, email, newPassword);
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.E2E)]
    [Trait(TraitName.TmsCase, "C24")]
    public async Task ChangeEmailWithConfirmation()
    {
        var baseUrl = _fixture.BaseUri.ToString().TrimEnd('/');
        var email = $"playwright-{Guid.NewGuid():N}@kokenz.local";
        var newEmail = $"playwright-new-{Guid.NewGuid():N}@kokenz.local";
        const string password = "Test123$";

        using var playwright = await Microsoft.Playwright.Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = true
        });
        var context = await browser.NewContextAsync(new BrowserNewContextOptions
        {
            IgnoreHTTPSErrors = true
        });
        var page = await context.NewPageAsync();

        await AuthSteps.RegisterAsync(page, baseUrl, email, password);

        await E2EWaiters.NavigateAndWaitForAppReadyAsync(page, $"{baseUrl}/Account/Manage/Email");
        await page.FillAsync("input[id='Input.NewEmail']", newEmail);
        await page.ClickAsync("form:has(input[id='Input.NewEmail']) button[type=submit]");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        await using var api = await playwright.APIRequest.NewContextAsync(new APIRequestNewContextOptions
        {
            BaseURL = baseUrl,
            IgnoreHTTPSErrors = true
        });
        var token = await AuthSteps.GetChangeEmailTokenAsync(api, email, newEmail);

        var confirmUrl = $"{baseUrl}/Account/ConfirmEmailChange?userId={Uri.EscapeDataString(token.UserId)}" +
                         $"&email={Uri.EscapeDataString(newEmail)}&code={Uri.EscapeDataString(token.Code)}";
        await E2EWaiters.NavigateAndWaitForAppReadyAsync(page, confirmUrl);

        var confirmStatus = page.Locator(".alert.alert-success");
        await confirmStatus.WaitForAsync();
        var confirmText = await confirmStatus.InnerTextAsync();
        confirmText.ShouldContain("Thank you for confirming your email change");

        await E2EWaiters.NavigateAndWaitForAppReadyAsync(page, $"{baseUrl}/Account/Manage");
        await AuthSteps.LogoutAsync(page);
        await AuthSteps.LoginAsync(page, baseUrl, newEmail, password);
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.E2E)]
    [Trait(TraitName.TmsCase, "C25")]
    public async Task DeleteAccountRemovesCredentials()
    {
        var baseUrl = _fixture.BaseUri.ToString().TrimEnd('/');
        var email = $"playwright-{Guid.NewGuid():N}@kokenz.local";
        const string password = "Test123$";

        using var playwright = await Microsoft.Playwright.Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = true
        });
        var context = await browser.NewContextAsync(new BrowserNewContextOptions
        {
            IgnoreHTTPSErrors = true
        });
        var page = await context.NewPageAsync();

        await AuthSteps.RegisterAsync(page, baseUrl, email, password);

        await E2EWaiters.NavigateAndWaitForAppReadyAsync(page, $"{baseUrl}/Account/Manage/DeletePersonalData");
        await page.FillAsync("input[id='Input.Password']", password);
        await page.ClickAsync("form:has(input[id='Input.Password']) button[type=submit]");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var deleteError = page.Locator(".alert.alert-danger");
        if (await deleteError.CountAsync() > 0)
        {
            var deleteErrorText = await deleteError.InnerTextAsync();
            throw new InvalidOperationException($"Delete account failed: {deleteErrorText}");
        }

        var verifyContext = await browser.NewContextAsync(new BrowserNewContextOptions
        {
            IgnoreHTTPSErrors = true
        });
        var verifyPage = await verifyContext.NewPageAsync();
        await AuthSteps.NavigateToLoginAsync(verifyPage, baseUrl);
        await AuthSteps.SubmitLoginAsync(verifyPage, email, password, rememberMe: false);

        var error = verifyPage.Locator(".alert.alert-danger");
        await error.WaitForAsync();
        var errorText = await error.InnerTextAsync();
        errorText.ShouldContain("Invalid login attempt");
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.E2E)]
    [Trait(TraitName.TmsCase, "C26")]
    public async Task DownloadPersonalDataExportsJson()
    {
        var baseUrl = _fixture.BaseUri.ToString().TrimEnd('/');
        var email = $"playwright-{Guid.NewGuid():N}@kokenz.local";
        const string password = "Test123$";

        using var playwright = await Microsoft.Playwright.Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = true
        });
        var context = await browser.NewContextAsync(new BrowserNewContextOptions
        {
            IgnoreHTTPSErrors = true,
            AcceptDownloads = true
        });
        var page = await context.NewPageAsync();

        await AuthSteps.RegisterAsync(page, baseUrl, email, password);

        await E2EWaiters.NavigateAndWaitForAppReadyAsync(page, $"{baseUrl}/Account/Manage/PersonalData");

        var download = await page.RunAndWaitForDownloadAsync(async () =>
        {
            await page.ClickAsync("form[action=\"Account/Manage/DownloadPersonalData\"] button[type=submit]");
        });

        var downloadPath = await download.PathAsync();
        downloadPath.ShouldNotBeNull();

        var json = await File.ReadAllTextAsync(downloadPath!);
        json.ShouldContain(email);
        json.ShouldContain("\"Email\"");
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.E2E)]
    [Trait(TraitName.TmsCase, "C27")]
    public async Task LinkExternalLoginAddsProvider()
    {
        var baseUrl = _fixture.BaseUri.ToString().TrimEnd('/');
        var email = $"playwright-{Guid.NewGuid():N}@kokenz.local";
        const string password = "Test123$";

        using var playwright = await Microsoft.Playwright.Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = true
        });
        var context = await browser.NewContextAsync(new BrowserNewContextOptions
        {
            IgnoreHTTPSErrors = true
        });
        var page = await context.NewPageAsync();

        await AuthSteps.RegisterAsync(page, baseUrl, email, password);

        await AuthSteps.StartLinkExternalLoginAsync(page, baseUrl, TestProvider, email);
        await page.WaitForURLAsync("**/Account/Manage/ExternalLogins**");

        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        var loginProviderInput = page.Locator($"input[name='LoginProvider'][value='{TestProvider}']");
        await loginProviderInput.WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Attached
        });
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.E2E)]
    [Trait(TraitName.TmsCase, "C28")]
    public async Task RemoveExternalLoginRemovesProvider()
    {
        var baseUrl = _fixture.BaseUri.ToString().TrimEnd('/');
        var email = $"playwright-{Guid.NewGuid():N}@kokenz.local";
        const string password = "Test123$";

        using var playwright = await Microsoft.Playwright.Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = true
        });
        var context = await browser.NewContextAsync(new BrowserNewContextOptions
        {
            IgnoreHTTPSErrors = true
        });
        var page = await context.NewPageAsync();

        await AuthSteps.RegisterAsync(page, baseUrl, email, password);

        await AuthSteps.StartLinkExternalLoginAsync(page, baseUrl, TestProvider, email);
        await page.WaitForURLAsync("**/Account/Manage/ExternalLogins**");

        var removeButton = page.Locator(
            $"form:has(input[name='LoginProvider'][value='{TestProvider}']) button[type=submit]");
        await removeButton.WaitForAsync();
        await removeButton.ClickAsync();

        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        var providerInput = page.Locator($"input[name='LoginProvider'][value='{TestProvider}']");
        (await providerInput.CountAsync()).ShouldBe(0);
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.E2E)]
    [Trait(TraitName.TmsCase, "C29")]
    public async Task SetPasswordForExternalOnlyAccount()
    {
        var baseUrl = _fixture.BaseUri.ToString().TrimEnd('/');
        var email = $"playwright-{Guid.NewGuid():N}@kokenz.local";
        const string password = "Local123$";

        using var playwright = await Microsoft.Playwright.Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = true
        });
        var context = await browser.NewContextAsync(new BrowserNewContextOptions
        {
            IgnoreHTTPSErrors = true
        });
        var page = await context.NewPageAsync();

        await AuthSteps.StartExternalLoginAsync(page, baseUrl, TestProvider, email, planKey: "free");
        await AuthSteps.EnsureProfileSelectedAsync(page, baseUrl, email);
        await page.WaitForURLAsync("**/Account/Manage**");

        await E2EWaiters.NavigateAndWaitForAppReadyAsync(page, $"{baseUrl}/Account/Manage/SetPassword");
        await page.FillAsync("input[id='Input.NewPassword']", password);
        await page.FillAsync("input[id='Input.ConfirmPassword']", password);
        await page.ClickAsync("form:has(input[id='Input.ConfirmPassword']) button[type=submit]");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var setPasswordError = page.Locator(".alert.alert-danger");
        if (await setPasswordError.CountAsync() > 0)
        {
            var setPasswordErrorText = await setPasswordError.InnerTextAsync();
            throw new InvalidOperationException($"Set password failed: {setPasswordErrorText}");
        }

        var verifyContext = await browser.NewContextAsync(new BrowserNewContextOptions
        {
            IgnoreHTTPSErrors = true
        });
        var verifyPage = await verifyContext.NewPageAsync();
        await AuthSteps.LoginAsync(verifyPage, baseUrl, email, password);
    }
}
