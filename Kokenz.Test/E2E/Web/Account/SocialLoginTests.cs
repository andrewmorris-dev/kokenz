using Kokenz.Test;
using Kokenz.Test.E2E.Infrastructure;
using Kokenz.Test.E2E.Shared;
using Microsoft.Playwright;

namespace Kokenz.Test.E2E.Web.Account;

[Collection(PlaywrightCollection.CollectionName)]
public class SocialLoginTests
{
    private const string TestProvider = "TestExternal";
    private readonly PlaywrightAppFixture _fixture;

    public SocialLoginTests(PlaywrightAppFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.E2E)]
    [Trait(TraitName.TmsCase, "C17")]
    public async Task SocialLoginCreatesAccount()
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

        await AuthSteps.StartExternalLoginAsync(page, baseUrl, TestProvider, email, planKey: "free");
        await AuthSteps.EnsureProfileSelectedAsync(page, baseUrl, email);
        await page.WaitForURLAsync("**/Account/Manage**");
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.E2E)]
    [Trait(TraitName.TmsCase, "C18")]
    public async Task SocialLoginSignsInExistingUser()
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

        await AuthSteps.StartExternalLoginAsync(page, baseUrl, TestProvider, email, planKey: "free");
        await AuthSteps.EnsureProfileSelectedAsync(page, baseUrl, email);
        await page.WaitForURLAsync("**/Account/Manage**");

        await AuthSteps.LogoutAsync(page);

        await AuthSteps.StartExternalLoginAsync(page, baseUrl, TestProvider, email, planKey: "free");
        await AuthSteps.EnsureProfileSelectedAsync(page, baseUrl, email);
        await page.WaitForURLAsync("**/Account/Manage**");
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.E2E)]
    [Trait(TraitName.TmsCase, "C19")]
    public async Task SocialLoginHonorsReturnUrl()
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

        await AuthSteps.StartExternalLoginAsync(page, baseUrl, TestProvider, email, returnUrl: "/pricing", planKey: "free");
        await AuthSteps.EnsureProfileSelectedAsync(page, baseUrl, email);
        await page.WaitForURLAsync("**/pricing");
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.E2E)]
    [Trait(TraitName.TmsCase, "C20")]
    public async Task ExternalLoginWithoutEmailClaimPromptsForEmail()
    {
        var baseUrl = _fixture.BaseUri.ToString().TrimEnd('/');
        var email = $"playwright-{Guid.NewGuid():N}@kokenz.local";
        var providerKey = Guid.NewGuid().ToString("N");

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

        await AuthSteps.StartExternalLoginAsync(
            page,
            baseUrl,
            TestProvider,
            email,
            includeEmail: false,
            providerKey: providerKey,
            planKey: "free");

        var emailInput = page.Locator("input[id='Input.Email']");
        await emailInput.WaitForAsync();
        (await emailInput.InputValueAsync()).ShouldBe("");

        await AuthSteps.CompleteExternalLoginAsync(page, email);
        await AuthSteps.EnsureProfileSelectedAsync(page, baseUrl, email);
        await page.WaitForURLAsync("**/Account/Manage**");
    }
}
