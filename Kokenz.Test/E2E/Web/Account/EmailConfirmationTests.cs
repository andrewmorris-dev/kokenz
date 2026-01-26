using Kokenz.Test;
using Kokenz.Test.E2E.Infrastructure;
using Kokenz.Test.E2E.Shared;
using Microsoft.Playwright;

namespace Kokenz.Test.E2E.Web.Account;

[Collection(PlaywrightCollection.CollectionName)]
public class EmailConfirmationTests
{
    private readonly PlaywrightAppFixture _fixture;

    public EmailConfirmationTests(PlaywrightAppFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.E2E)]
    [Trait(TraitName.TmsCase, "C31")]
    public async Task ResendEmailConfirmationShowsSuccessMessage()
    {
        var baseUrl = _fixture.BaseUri.ToString().TrimEnd('/');
        var email = $"playwright-{Guid.NewGuid():N}@kokenz.local";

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

        await E2EWaiters.NavigateAndWaitForAppReadyAsync(page, $"{baseUrl}/Account/ResendEmailConfirmation");
        await page.FillAsync("input[id='Input.Email']", email);
        await page.ClickAsync("form:has(input[id='Input.Email']) button[type=submit]");

        var status = page.Locator(".alert.alert-success");
        await status.WaitForAsync();
        var statusText = await status.InnerTextAsync();
        statusText.ShouldContain("Verification email sent");
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.E2E)]
    [Trait(TraitName.TmsCase, "C32")]
    public async Task RegisterConfirmationShowsCheckEmailMessage()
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

        await E2EWaiters.NavigateAndWaitForAppReadyAsync(
            page,
            $"{baseUrl}/Account/RegisterConfirmation?email={Uri.EscapeDataString(email)}");

        await page.Locator("span:has-text(\"Check your email\")").WaitForAsync();
        var alert = page.Locator("p[role='alert']");
        await alert.WaitForAsync();
        var alertText = await alert.InnerTextAsync();
        alertText.ShouldContain("Please check your email");
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.E2E)]
    [Trait(TraitName.TmsCase, "C33")]
    public async Task ManageEmailSendVerificationShowsSuccessMessage()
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
        await E2EWaiters.NavigateAndWaitForAppReadyAsync(page, $"{baseUrl}/Account/Manage/Email");
        await page.ClickAsync("button[form='send-verification-form']");

        var status = page.Locator(".alert.alert-success");
        await status.WaitForAsync();
        var statusText = await status.InnerTextAsync();
        statusText.ShouldContain("Verification email sent");
    }
}
