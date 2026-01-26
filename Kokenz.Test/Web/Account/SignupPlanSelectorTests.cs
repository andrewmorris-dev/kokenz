using Bunit;
using Kokenz.Web.Client.Models.Pricing;
using Kokenz.Web.Components.Account.Shared;
using Microsoft.AspNetCore.Components;

namespace Kokenz.Test.Web.Account;

public class SignupPlanSelectorTests : BunitContext
{
    [Fact]
    public void CollapsedSelectionShowsOnlySelectedPlanAndExpandLink()
    {
        var plans = BuildPlans();

        var cut = Render<SignupPlanSelector>(parameters => parameters
            .Add(p => p.Plans, plans)
            .Add(p => p.SelectedPlanKey, "family")
            .Add(p => p.PreferredInterval, "annual")
            .Add(p => p.ShowOnlySelected, true));

        cut.FindAll("button[data-plan-key]").Count.ShouldBe(1);
        cut.Find("button[data-plan-key='family']").ShouldNotBeNull();
        cut.Find("button.btn-link").TextContent.ShouldContain("Choose a different plan");
    }

    [Fact]
    public void ExpandShowsAllPlans()
    {
        var plans = BuildPlans();

        var cut = Render<SignupPlanSelector>(parameters => parameters
            .Add(p => p.Plans, plans)
            .Add(p => p.SelectedPlanKey, "family")
            .Add(p => p.PreferredInterval, "annual")
            .Add(p => p.ShowOnlySelected, true));

        cut.Find("button.btn-link").Click();

        cut.FindAll("button[data-plan-key]").Count.ShouldBe(2);
        cut.Find("button[data-plan-key='free']").ShouldNotBeNull();
        cut.Find("button[data-plan-key='family']").ShouldNotBeNull();
    }

    [Fact]
    public void SelectedPlanUsesBaseColorHighlight()
    {
        var plans = BuildPlans();

        var cut = Render<SignupPlanSelector>(parameters => parameters
            .Add(p => p.Plans, plans)
            .Add(p => p.SelectedPlanKey, "family")
            .Add(p => p.PreferredInterval, "annual")
            .Add(p => p.ShowOnlySelected, true));

        var selected = cut.Find("button[data-plan-key='family']");
        selected.ClassList.ShouldContain("bg-base-color");
    }

    [Fact]
    public void MonthlyToggleUpdatesSelection()
    {
        var plans = BuildPlans();
        PlanSelection? selection = null;

        var cut = Render<SignupPlanSelector>(parameters => parameters
            .Add(p => p.Plans, plans)
            .Add(p => p.SelectedPlanKey, "family")
            .Add(p => p.PreferredInterval, "annual")
            .Add(p => p.ShowOnlySelected, true)
            .Add(p => p.OnSelectionChanged, EventCallback.Factory.Create<PlanSelection>(
                this,
                value => selection = value)));

        var monthlyButton = cut.FindAll("button")
            .First(button => button.TextContent.Contains("Monthly", StringComparison.OrdinalIgnoreCase));
        monthlyButton.Click();

        selection.ShouldNotBeNull();
        selection!.PlanKey.ShouldBe("family");
        selection.OptionId.ShouldBe("monthly");
        selection.PreferredInterval.ShouldBe("monthly");
    }

    private static IReadOnlyList<PricingPlanViewModel> BuildPlans()
    {
        var free = new PricingPlanViewModel(
            "tab_free",
            "free",
            null,
            "Free",
            "Basic",
            "Free",
            "Free",
            "Free tier note",
            true,
            new[]
            {
                new PricingOptionViewModel("free", "Free", "$0", "Free", null)
            },
            new[]
            {
                new PricingFeatureViewModel("One profile", true)
            });

        var family = new PricingPlanViewModel(
            "tab_family",
            "family",
            null,
            "Family",
            "Standard",
            "Family plan",
            "Family",
            "Family plan note",
            true,
            new[]
            {
                new PricingOptionViewModel("annual", "Annual", "$9.99", "Billed annually", null),
                new PricingOptionViewModel("monthly", "Monthly", "$12.99", "Per month", null)
            },
            new[]
            {
                new PricingFeatureViewModel("Multiple profiles", true)
            });

        return new[] { free, family };
    }
}
