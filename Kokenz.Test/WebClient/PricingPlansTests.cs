using Bunit;
using Kokenz.Web.Client.Components;
using Xunit;

namespace Kokenz.Test.WebClient;

public class PricingPlansTests : BunitContext
{
    [Fact]
    public void SelectsFirstPlanByDefault()
    {
        var cut = Render<PricingPlans>();

        var navLinks = cut.FindAll("a.nav-link");
        navLinks[0].ClassList.ShouldContain("active");
        for (var i = 1; i < navLinks.Count; i++)
        {
            navLinks[i].ClassList.ShouldNotContain("active");
        }
    }

    [Fact]
    public void ClickUpdatesActivePlan()
    {
        var cut = Render<PricingPlans>();

        var navLinks = cut.FindAll("a.nav-link");
        navLinks[1].Click();

        navLinks = cut.FindAll("a.nav-link");
        navLinks[1].ClassList.ShouldContain("active");
        navLinks[0].ClassList.ShouldNotContain("active");
    }

    [Fact]
    public void FamilyBillingToggleUpdatesPriceSuffix()
    {
        var cut = Render<PricingPlans>();

        var familyPanel = cut.Find("#tab_family");
        var monthlySuffix = familyPanel.QuerySelector("span[data-plan-suffix='tab_family']");
        monthlySuffix.ShouldNotBeNull();
        monthlySuffix.TextContent.ShouldContain("Per month");

        var annualButton = familyPanel.QuerySelector("button[data-plan-id='tab_family'][data-billing-option='annual']");
        annualButton.ShouldNotBeNull();
        annualButton.Click();

        familyPanel = cut.Find("#tab_family");
        var annualSuffix = familyPanel.QuerySelector("span[data-plan-suffix='tab_family']");
        annualSuffix.ShouldNotBeNull();
        annualSuffix.TextContent.ShouldContain("Billed annually");
    }

    [Fact]
    public void BillingToggleUpdatesNavPriceSuffix()
    {
        var cut = Render<PricingPlans>();

        var familyNav = cut.Find("a[aria-controls='tab_family']");
        var monthlySuffix = familyNav.QuerySelector("span.opacity-7");
        monthlySuffix.ShouldNotBeNull();
        monthlySuffix.TextContent.ShouldContain("Per month");

        cut.Find("#tab_family button[data-plan-id='tab_family'][data-billing-option='annual']").Click();

        familyNav = cut.Find("a[aria-controls='tab_family']");
        var annualSuffix = familyNav.QuerySelector("span.opacity-7");
        annualSuffix.ShouldNotBeNull();
        annualSuffix.TextContent.ShouldContain("Billed annually");
    }

    [Fact]
    public void BillingToggleIsPlanSpecific()
    {
        var cut = Render<PricingPlans>();

        var familyPanel = cut.Find("#tab_family");
        var familyPlusPanel = cut.Find("#tab_family_plus");

        var familyMonthly = familyPanel.QuerySelector("span[data-plan-suffix='tab_family']");
        familyMonthly.ShouldNotBeNull();
        familyMonthly.TextContent.ShouldContain("Per month");

        var familyPlusMonthly = familyPlusPanel.QuerySelector("span[data-plan-suffix='tab_family_plus']");
        familyPlusMonthly.ShouldNotBeNull();
        familyPlusMonthly.TextContent.ShouldContain("Per month");

        var annualButton = familyPanel.QuerySelector("button[data-plan-id='tab_family'][data-billing-option='annual']");
        annualButton.ShouldNotBeNull();
        annualButton.Click();

        familyPanel = cut.Find("#tab_family");
        familyPlusPanel = cut.Find("#tab_family_plus");

        var familyAnnual = familyPanel.QuerySelector("span[data-plan-suffix='tab_family']");
        familyAnnual.ShouldNotBeNull();
        familyAnnual.TextContent.ShouldContain("Billed annually");

        var familyPlusStillMonthly = familyPlusPanel.QuerySelector("span[data-plan-suffix='tab_family_plus']");
        familyPlusStillMonthly.ShouldNotBeNull();
        familyPlusStillMonthly.TextContent.ShouldContain("Per month");
    }

    [Fact]
    public void BillingToggleRendersOnlyForPlansWithMultipleOptions()
    {
        var cut = Render<PricingPlans>();

        cut.FindAll("button[data-plan-id='tab_family']").Count.ShouldBeGreaterThan(0);
        cut.FindAll("button[data-plan-id='tab_family_plus']").Count.ShouldBeGreaterThan(0);
        cut.FindAll("button[data-plan-id='tab_free']").Count.ShouldBe(0);
        cut.FindAll("button[data-plan-id='tab_founders']").Count.ShouldBe(0);

        cut.Find("#tab_free span[data-plan-suffix='tab_free']").TextContent.ShouldContain("Free");
        cut.Find("#tab_founders span[data-plan-suffix='tab_founders']").TextContent.ShouldContain("One-time");
    }

    [Fact]
    public void VisiblePlansRenderMatchingNavAndPanels()
    {
        var cut = Render<PricingPlans>();

        var navLinks = cut.FindAll("a.nav-link");
        var tabPanes = cut.FindAll(".tab-content .tab-pane");

        navLinks.Count.ShouldBe(tabPanes.Count);
    }

    [Fact]
    public void FamilyAndFamilyPlusHaveMonthlyAndAnnualOptions()
    {
        var cut = Render<PricingPlans>();

        cut.Find("button[data-plan-id='tab_family'][data-billing-option='monthly']").TextContent.ShouldContain("Monthly");
        cut.Find("button[data-plan-id='tab_family'][data-billing-option='annual']").TextContent.ShouldContain("Annual");

        cut.Find("button[data-plan-id='tab_family_plus'][data-billing-option='monthly']").TextContent.ShouldContain("Monthly");
        cut.Find("button[data-plan-id='tab_family_plus'][data-billing-option='annual']").TextContent.ShouldContain("Annual");
    }

    [Fact]
    public void FamilyPlusDefaultsToMonthlyBilling()
    {
        var cut = Render<PricingPlans>();

        var familyPlusPanel = cut.Find("#tab_family_plus");
        var monthlySuffix = familyPlusPanel.QuerySelector("span[data-plan-suffix='tab_family_plus']");
        monthlySuffix.ShouldNotBeNull();
        monthlySuffix.TextContent.ShouldContain("Per month");
    }
}
