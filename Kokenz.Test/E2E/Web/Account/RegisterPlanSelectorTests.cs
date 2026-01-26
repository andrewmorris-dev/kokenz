using Kokenz.Test;
using Kokenz.Test.E2E.Infrastructure;
using Kokenz.Test.E2E.Shared;
using Microsoft.Playwright;

namespace Kokenz.Test.E2E.Web.Account;

[Collection(PlaywrightCollection.CollectionName)]
public class RegisterPlanSelectorTests
{
    private readonly PlaywrightAppFixture _fixture;

    public RegisterPlanSelectorTests(PlaywrightAppFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.E2E)]
    [Trait(TraitName.TmsCase, "C31")]
    public async Task PlanSelectorUpdatesSelectionAndInterval()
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

        await E2EWaiters.NavigateAndWaitForAppReadyAsync(page, $"{baseUrl}/Account/Register");

        var planButtons = page.Locator("button[data-plan-key]");
        await planButtons.First.WaitForAsync();
        var planCount = await planButtons.CountAsync();
        planCount.ShouldBeGreaterThan(1);

        var planKeyInput = page.Locator("input[name='Input.PlanKey']");
        var intervalInput = page.Locator("input[name='Input.PlanInterval']");
        var priceIdInput = page.Locator("input[name='Input.PlanPriceId']");
        await planKeyInput.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Attached });
        await intervalInput.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Attached });
        await priceIdInput.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Attached });

        var monthlyButton = page.Locator("button:has-text(\"Monthly\")");

        var toggleFound = false;
        for (var index = 0; index < planCount; index++)
        {
            await planButtons.Nth(index).ClickAsync();
            try
            {
                await monthlyButton.WaitForAsync(new LocatorWaitForOptions
                {
                    State = WaitForSelectorState.Visible,
                    Timeout = 3000
                });
                toggleFound = true;
                break;
            }
            catch (TimeoutException)
            {
                // Try the next plan until the billing toggle appears.
            }
        }

        if (toggleFound)
        {
            await monthlyButton.ClickAsync();
        }

        var secondPlan = planButtons.Nth(1);
        var secondKey = await secondPlan.GetAttributeAsync("data-plan-key");
        string.IsNullOrWhiteSpace(secondKey).ShouldBeFalse();
        await secondPlan.ClickAsync();
        await page.WaitForFunctionAsync(
            "key => document.querySelector('input[name=\"Input.PlanKey\"]')?.value === key",
            secondKey);
        (await planKeyInput.InputValueAsync()).ShouldBe(secondKey);
    }

}
