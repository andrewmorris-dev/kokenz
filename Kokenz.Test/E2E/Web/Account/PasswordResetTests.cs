using System.Text;
using Kokenz.Test;
using Kokenz.Test.E2E.Infrastructure;
using Kokenz.Test.E2E.Shared;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Playwright;

namespace Kokenz.Test.E2E.Web.Account;

[Collection(PlaywrightCollection.CollectionName)]
public class PasswordResetTests
{
    private readonly PlaywrightAppFixture _fixture;

    public PasswordResetTests(PlaywrightAppFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.E2E)]
    [Trait(TraitName.TmsCase, "C12")]
    public async Task RequestResetForConfirmedUser()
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
        await AuthSteps.LogoutAsync(page);

        await using var api = await playwright.APIRequest.NewContextAsync(new APIRequestNewContextOptions
        {
            BaseURL = baseUrl,
            IgnoreHTTPSErrors = true
        });
        await AuthSteps.ConfirmEmailAsync(api, email);

        await E2EWaiters.NavigateAndWaitForAppReadyAsync(page, $"{baseUrl}/Account/ForgotPassword");
        await page.FillAsync("input[id='Input.Email']", email);
        await page.ClickAsync("form:has(input[id='Input.Email']) button[type=submit]");

        await page.WaitForURLAsync("**/Account/ForgotPasswordConfirmation**");
        page.Url.ShouldContain("/Account/ForgotPasswordConfirmation");
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.E2E)]
    [Trait(TraitName.TmsCase, "C13")]
    public async Task ResetPasswordWithValidToken()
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
        await AuthSteps.LogoutAsync(page);

        await using var api = await playwright.APIRequest.NewContextAsync(new APIRequestNewContextOptions
        {
            BaseURL = baseUrl,
            IgnoreHTTPSErrors = true
        });
        await AuthSteps.ConfirmEmailAsync(api, email);
        var code = await AuthSteps.GetPasswordResetCodeAsync(api, email);

        await E2EWaiters.NavigateAndWaitForAppReadyAsync(
            page,
            $"{baseUrl}/Account/ResetPassword?code={Uri.EscapeDataString(code)}");
        await page.FillAsync("input[id='Input.Email']", email);
        await page.FillAsync("input[id='Input.Password']", newPassword);
        await page.FillAsync("input[id='Input.ConfirmPassword']", newPassword);
        await page.ClickAsync("form:has(input[id='Input.ConfirmPassword']) button[type=submit]");

        await page.WaitForURLAsync("**/Account/ResetPasswordConfirmation**");
        page.Url.ShouldContain("/Account/ResetPasswordConfirmation");

        await AuthSteps.LoginAsync(page, baseUrl, email, newPassword);
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.E2E)]
    [Trait(TraitName.TmsCase, "C14")]
    public async Task InvalidResetTokenShowsError()
    {
        var baseUrl = _fixture.BaseUri.ToString().TrimEnd('/');
        var email = $"playwright-{Guid.NewGuid():N}@kokenz.local";
        const string password = "Test123$";
        const string newPassword = "NewTest123$";
        var invalidCode = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes("invalid-token"));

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
        await AuthSteps.LogoutAsync(page);

        await E2EWaiters.NavigateAndWaitForAppReadyAsync(
            page,
            $"{baseUrl}/Account/ResetPassword?code={invalidCode}");
        await page.FillAsync("input[id='Input.Email']", email);
        await page.FillAsync("input[id='Input.Password']", newPassword);
        await page.FillAsync("input[id='Input.ConfirmPassword']", newPassword);
        await page.ClickAsync("form:has(input[id='Input.ConfirmPassword']) button[type=submit]");

        var error = page.Locator(".alert.alert-danger");
        await error.WaitForAsync();
        var errorText = await error.InnerTextAsync();
        errorText.ShouldContain("Invalid token", Case.Insensitive);
        page.Url.ShouldContain("/Account/ResetPassword");
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.E2E)]
    [Trait(TraitName.TmsCase, "C15")]
    public async Task MissingResetTokenRedirects()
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

        await E2EWaiters.NavigateAndWaitForAppReadyAsync(page, $"{baseUrl}/Account/ResetPassword");
        await page.WaitForURLAsync("**/Account/InvalidPasswordReset**");
        page.Url.ShouldContain("/Account/InvalidPasswordReset");
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.E2E)]
    [Trait(TraitName.TmsCase, "C16")]
    public async Task UnknownEmailStillShowsConfirmation()
    {
        var baseUrl = _fixture.BaseUri.ToString().TrimEnd('/');
        var email = $"unknown-{Guid.NewGuid():N}@kokenz.local";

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

        await E2EWaiters.NavigateAndWaitForAppReadyAsync(page, $"{baseUrl}/Account/ForgotPassword");
        await page.FillAsync("input[id='Input.Email']", email);
        await page.ClickAsync("form:has(input[id='Input.Email']) button[type=submit]");

        await page.WaitForURLAsync("**/Account/ForgotPasswordConfirmation**");
        page.Url.ShouldContain("/Account/ForgotPasswordConfirmation");
    }
}
