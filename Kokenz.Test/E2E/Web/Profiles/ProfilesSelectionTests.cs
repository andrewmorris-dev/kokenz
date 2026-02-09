using Kokenz.Test;
using Kokenz.Test.E2E.Infrastructure;
using Kokenz.Test.E2E.Shared;
using Microsoft.Playwright;

namespace Kokenz.Test.E2E.Web.Profiles;

[Collection(PlaywrightCollection.CollectionName)]
public sealed class ProfilesSelectionTests
{
    private readonly PlaywrightAppFixture _fixture;

    public ProfilesSelectionTests(PlaywrightAppFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.E2E)]
    [Trait(TraitName.TmsCase, "C36")]
    public async Task NewUserCanCreateAndSelectParentProfile_ReturnUrlHonored()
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

        // Register with a ReturnUrl that is not /Account/Manage to validate the profile selector redirect.
        await E2EWaiters.NavigateAndWaitForAppReadyAsync(
            page,
            $"{baseUrl}/Account/Register?ReturnUrl={Uri.EscapeDataString("/pricing")}");

        await page.FillAsync("input[id='Input.Email']", email);
        await page.FillAsync("input[id='Input.Password']", password);
        await page.FillAsync("input[id='Input.ConfirmPassword']", password);
        await page.ClickAsync("form:has(input[id='Input.Email']) button[type=submit]");

        await page.WaitForURLAsync("**/profiles**");
        await AuthSteps.EnsureProfileSelectedAsync(page, baseUrl, email, pin: "1234");

        await page.WaitForURLAsync("**/pricing**");
        page.Url.ShouldContain("/pricing");
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.E2E)]
    [Trait(TraitName.TmsCase, "C37")]
    public async Task InvalidPinShowsErrorAndStaysOnProfiles()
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

        // Ensure the parent profile exists and the PIN is set.
        await AuthSteps.RegisterAsync(page, baseUrl, email, password);

        await E2EWaiters.NavigateAndWaitForAppReadyAsync(page, $"{baseUrl}/profiles?returnUrl=%2Fpricing");

        var profileCard = page.Locator("form[action=\"/api/gateway/profiles/select\"] button:has(img)").First;
        await profileCard.ClickAsync();

        var pinDialog = page.Locator(".kokenz-overlay-dialog:has-text(\"Enter PIN\"):visible");
        await pinDialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible });
        var pinInput = pinDialog.Locator("input[name='pin']");
        await pinInput.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible });
        await pinInput.FillAsync("0000");
        (await pinInput.InputValueAsync()).ShouldBe("0000");

        await page.RunAndWaitForNavigationAsync(async () =>
            {
                await pinDialog.Locator("button[type='submit']:has-text(\"Continue\")").ClickAsync();
            },
            new PageRunAndWaitForNavigationOptions
            {
                WaitUntil = WaitUntilState.Load,
                Timeout = 15000
            });
        await E2EWaiters.WaitForAppReadyAsync(page);

        page.Url.ShouldContain("/profiles");
        page.Url.ShouldContain("error=pin_invalid");

        pinDialog = page.Locator(".kokenz-overlay-dialog:has-text(\"Enter PIN\")");
        await pinDialog.WaitForAsync();
        var error = pinDialog.Locator(".alert.alert-danger");
        await error.WaitForAsync();
        (await error.InnerTextAsync()).ShouldContain("incorrect");
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.E2E)]
    [Trait(TraitName.TmsCase, "C38")]
    public async Task ParentProfileLocksAfterMaxPinFailures()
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

        // Ensure the parent profile exists and the PIN is set.
        await AuthSteps.RegisterAsync(page, baseUrl, email, password);

        await E2EWaiters.NavigateAndWaitForAppReadyAsync(page, $"{baseUrl}/profiles?returnUrl=%2Fpricing");

        // First open the dialog.
        var profileCard = page.Locator("form[action=\"/api/gateway/profiles/select\"] button:has(img)").First;
        await profileCard.ClickAsync();

        for (var attempt = 0; attempt < 6; attempt++)
        {
            await E2EWaiters.WaitForAppReadyAsync(page);
            var pinDialog = page.Locator(".kokenz-overlay-dialog:has-text(\"Enter PIN\"):visible");
            await pinDialog.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible });

            var pinInput = pinDialog.Locator("input[name='pin']");
            await pinInput.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible });
            await pinInput.FillAsync("0000");
            (await pinInput.InputValueAsync()).ShouldBe("0000");

            await page.RunAndWaitForNavigationAsync(async () =>
                {
                    await pinDialog.Locator("button[type='submit']:has-text(\"Continue\")").ClickAsync();
                },
                new PageRunAndWaitForNavigationOptions
                {
                    WaitUntil = WaitUntilState.Load,
                    Timeout = 15000
                });

            if (page.Url.Contains("error=pin_locked", StringComparison.OrdinalIgnoreCase))
            {
                break;
            }

            // The error should be for invalid PIN until the lockout attempt.
            page.Url.ShouldContain("error=pin_invalid");
        }

        page.Url.ShouldContain("error=pin_locked");

        var pinDialogAfterLock = page.Locator(".kokenz-overlay-dialog:has-text(\"Enter PIN\")");
        await pinDialogAfterLock.WaitForAsync();
        var error = pinDialogAfterLock.Locator(".alert.alert-danger");
        await error.WaitForAsync();
        (await error.InnerTextAsync()).ShouldContain("locked");

        // The card should reflect the locked state (disabled).
        var lockedCard = page.Locator("button:has-text(\"PIN locked\")").First;
        await lockedCard.WaitForAsync();
        (await lockedCard.IsDisabledAsync()).ShouldBeTrue();
    }
}
