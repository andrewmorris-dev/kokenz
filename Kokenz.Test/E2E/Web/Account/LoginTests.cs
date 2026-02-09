using Kokenz.Test;
using Kokenz.Test.E2E.Infrastructure;
using Kokenz.Test.E2E.Shared;
using Microsoft.Playwright;

namespace Kokenz.Test.E2E.Web.Account;

[Collection(PlaywrightCollection.CollectionName)]
public class LoginTests
{
    private readonly PlaywrightAppFixture _fixture;

    public LoginTests(PlaywrightAppFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.E2E)]
    [Trait(TraitName.TmsCase, "C1")]
    public async Task UserCanRegisterThenLogin()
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
        await AuthSteps.LoginAsync(page, baseUrl, email, password);
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.E2E)]
    [Trait(TraitName.TmsCase, "C2")]
    public async Task UserCanLoginWithExistingUser()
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
        await AuthSteps.LoginAsync(page, baseUrl, email, password);
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.E2E)]
    [Trait(TraitName.TmsCase, "C3")]
    public async Task ReturnUrlIsHonoredAfterLogin()
    {
        var baseUrl = _fixture.BaseUri.ToString().TrimEnd('/');
        var email = $"playwright-{Guid.NewGuid():N}@kokenz.local";
        const string password = "Test123$";
        const string returnUrl = "/pricing";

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

        await AuthSteps.NavigateToLoginAsync(page, baseUrl, returnUrl);
        await AuthSteps.SubmitLoginAsync(page, email, password, rememberMe: false);

        await AuthSteps.EnsureProfileSelectedAsync(page, baseUrl, email);
        await page.WaitForURLAsync("**/pricing");
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.E2E)]
    [Trait(TraitName.TmsCase, "C4")]
    public async Task InvalidPasswordShowsError()
    {
        var baseUrl = _fixture.BaseUri.ToString().TrimEnd('/');
        var email = $"playwright-{Guid.NewGuid():N}@kokenz.local";
        const string password = "Test123$";
        const string wrongPassword = "Wrong123$";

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

        await AuthSteps.NavigateToLoginAsync(page, baseUrl);
        await AuthSteps.SubmitLoginAsync(page, email, wrongPassword, rememberMe: false);

        var error = page.Locator(".alert.alert-danger");
        await error.WaitForAsync();
        var errorText = await error.InnerTextAsync();
        errorText.ShouldContain("Invalid login attempt");
        page.Url.ShouldContain("/Account/Login");
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.E2E)]
    [Trait(TraitName.TmsCase, "C5")]
    public async Task UnknownEmailShowsError()
    {
        var baseUrl = _fixture.BaseUri.ToString().TrimEnd('/');
        var email = $"unknown-{Guid.NewGuid():N}@kokenz.local";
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

        await AuthSteps.NavigateToLoginAsync(page, baseUrl);
        await AuthSteps.SubmitLoginAsync(page, email, password, rememberMe: false);

        var error = page.Locator(".alert.alert-danger");
        await error.WaitForAsync();
        var errorText = await error.InnerTextAsync();
        errorText.ShouldContain("Invalid login attempt");
        page.Url.ShouldContain("/Account/Login");
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.E2E)]
    [Trait(TraitName.TmsCase, "C6")]
    public async Task RememberMePersistsSession()
    {
        var baseUrl = _fixture.BaseUri.ToString().TrimEnd('/');
        var email = $"playwright-{Guid.NewGuid():N}@kokenz.local";
        const string password = "Test123$";
        var userDataDir = Path.Combine(Path.GetTempPath(), $"kokenz-e2e-{Guid.NewGuid():N}");

        using var playwright = await Microsoft.Playwright.Playwright.CreateAsync();
        try
        {
            await using (var context = await playwright.Chromium.LaunchPersistentContextAsync(userDataDir,
                             new BrowserTypeLaunchPersistentContextOptions
                             {
                                 Headless = true,
                                 IgnoreHTTPSErrors = true
                             }))
            {
                var page = await context.NewPageAsync();

                await AuthSteps.RegisterAsync(page, baseUrl, email, password);
                await AuthSteps.LogoutAsync(page);

                await AuthSteps.NavigateToLoginAsync(page, baseUrl, "/Account/Manage");
                await AuthSteps.SubmitLoginAsync(page, email, password, rememberMe: true);
                await AuthSteps.EnsureProfileSelectedAsync(page, baseUrl, email);
                await page.WaitForURLAsync("**/Account/Manage**");
            }

            await using (var context = await playwright.Chromium.LaunchPersistentContextAsync(userDataDir,
                             new BrowserTypeLaunchPersistentContextOptions
                             {
                                 Headless = true,
                                 IgnoreHTTPSErrors = true
                             }))
            {
                var page = await context.NewPageAsync();
                await E2EWaiters.NavigateAndWaitForAppReadyAsync(page, $"{baseUrl}/");

                await page.Locator("form[action=\"Account/Logout\"] button:has-text(\"Logout\")").WaitForAsync();
            }
        }
        finally
        {
            if (Directory.Exists(userDataDir))
            {
                Directory.Delete(userDataDir, recursive: true);
            }
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.E2E)]
    [Trait(TraitName.TmsCase, "C7")]
    public async Task EmailLoginIsCaseInsensitive()
    {
        var baseUrl = _fixture.BaseUri.ToString().TrimEnd('/');
        var email = $"playwright-{Guid.NewGuid():N}@kokenz.local";
        var mixedCaseEmail = email.ToUpperInvariant();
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

        await AuthSteps.NavigateToLoginAsync(page, baseUrl, "/Account/Manage");
        await AuthSteps.SubmitLoginAsync(page, mixedCaseEmail, password, rememberMe: false);
        await AuthSteps.EnsureProfileSelectedAsync(page, baseUrl, email);
        await page.WaitForURLAsync("**/Account/Manage**");
    }
}
