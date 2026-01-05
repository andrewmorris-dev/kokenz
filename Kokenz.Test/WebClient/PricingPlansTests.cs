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
        navLinks[1].ClassList.ShouldNotContain("active");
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
}
