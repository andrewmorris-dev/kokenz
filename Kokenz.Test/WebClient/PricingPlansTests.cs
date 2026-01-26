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
        var annualSuffix = familyPanel.QuerySelector("span[data-plan-suffix='tab_family']");
        annualSuffix.ShouldNotBeNull();
        annualSuffix.TextContent.ShouldContain("Billed annually");

        var monthlyButton = familyPanel.QuerySelector("button[data-plan-id='tab_family'][data-billing-option='monthly']");
        monthlyButton.ShouldNotBeNull();
        monthlyButton.Click();

        familyPanel = cut.Find("#tab_family");
        var monthlySuffix = familyPanel.QuerySelector("span[data-plan-suffix='tab_family']");
        monthlySuffix.ShouldNotBeNull();
        monthlySuffix.TextContent.ShouldContain("Per month");
    }

    [Fact]
    public void BillingToggleSyncsAcrossSubscriptionPlans()
    {
        var cut = Render<PricingPlans>();

        var familyPanel = cut.Find("#tab_family");
        var familyPlusPanel = cut.Find("#tab_family_plus");

        var familyAnnual = familyPanel.QuerySelector("span[data-plan-suffix='tab_family']");
        familyAnnual.ShouldNotBeNull();
        familyAnnual.TextContent.ShouldContain("Billed annually");

        var familyPlusAnnual = familyPlusPanel.QuerySelector("span[data-plan-suffix='tab_family_plus']");
        familyPlusAnnual.ShouldNotBeNull();
        familyPlusAnnual.TextContent.ShouldContain("Billed annually");

        var monthlyButton = familyPanel.QuerySelector("button[data-plan-id='tab_family'][data-billing-option='monthly']");
        monthlyButton.ShouldNotBeNull();
        monthlyButton.Click();

        familyPanel = cut.Find("#tab_family");
        familyPlusPanel = cut.Find("#tab_family_plus");

        var familyMonthly = familyPanel.QuerySelector("span[data-plan-suffix='tab_family']");
        familyMonthly.ShouldNotBeNull();
        familyMonthly.TextContent.ShouldContain("Per month");

        var familyPlusMonthly = familyPlusPanel.QuerySelector("span[data-plan-suffix='tab_family_plus']");
        familyPlusMonthly.ShouldNotBeNull();
        familyPlusMonthly.TextContent.ShouldContain("Per month");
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
    public void FamilyPlusDefaultsToAnnualBilling()
    {
        var cut = Render<PricingPlans>();

        var familyPlusPanel = cut.Find("#tab_family_plus");
        var annualSuffix = familyPlusPanel.QuerySelector("span[data-plan-suffix='tab_family_plus']");
        annualSuffix.ShouldNotBeNull();
        annualSuffix.TextContent.ShouldContain("Billed annually");
    }
}
