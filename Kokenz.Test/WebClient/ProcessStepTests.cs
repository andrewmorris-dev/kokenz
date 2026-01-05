using Bunit;
using Kokenz.Web.Client.Components.Base;
using Xunit;

namespace Kokenz.Test.WebClient;

public class ProcessStepTests : BunitContext
{
    [Fact]
    public void HidesSeparatorWhenDisabled()
    {
        var cut = Render<ProcessStep>(parameters => parameters
            .Add(p => p.ShowSeparator, false)
            .Add(p => p.Title, "Step")
            .Add(p => p.Description, "Do the thing")
            .Add(p => p.Number, "01"));

        cut.FindAll(".progress-step-separator").ShouldBeEmpty();
    }

    [Fact]
    public void AddsMediumWeightClassWhenEnabled()
    {
        var cut = Render<ProcessStep>(parameters => parameters
            .Add(p => p.UseMediumWeight, true)
            .Add(p => p.Title, "Step")
            .Add(p => p.Description, "Do the thing")
            .Add(p => p.Number, "01"));

        var icon = cut.Find(".process-step-icon");
        icon.ClassList.ShouldContain("fw-600");
    }
}
