using Kokenz.Test;
using Kokenz.Test.E2E.Infrastructure;
using Kokenz.Test.E2E.Shared;
using Microsoft.Playwright;

namespace Kokenz.Test.E2E.Web.Account;

[Collection(PlaywrightCollection.CollectionName)]
public class LogoutTests
{
    private readonly PlaywrightAppFixture _fixture;

    public LogoutTests(PlaywrightAppFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.E2E)]
    [Trait(TraitName.TmsCase, "C9")]
    public async Task UserCanLogout()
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
        await page.Locator("a:has-text(\"Sign in\")").WaitForAsync();
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.E2E)]
    [Trait(TraitName.TmsCase, "C10")]
    public async Task LogoutBlocksProtectedPage()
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

        await E2EWaiters.NavigateAndWaitForAppReadyAsync(page, $"{baseUrl}/Account/Manage");
        await page.WaitForURLAsync("**/Account/Login**");
        page.Url.ShouldContain("/Account/Login");
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.E2E)]
    [Trait(TraitName.TmsCase, "C11")]
    public async Task LogoutHonorsReturnUrl()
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

        await page.EvaluateAsync(@"(returnUrl) => {
            const form = document.querySelector('form[action=""Account/Logout""]');
            if (!form) {
                throw new Error('Logout form not found.');
            }

            const input = form.querySelector('input[name=""ReturnUrl""]');
            if (input) {
                input.value = returnUrl;
            } else {
                const newInput = document.createElement('input');
                newInput.type = 'hidden';
                newInput.name = 'ReturnUrl';
                newInput.value = returnUrl;
                form.appendChild(newInput);
            }

            form.submit();
        }", "pricing");

        await page.WaitForURLAsync("**/pricing");
        page.Url.ShouldContain("/pricing");
    }
}
