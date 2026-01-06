using Bunit;
using Kokenz.Web.Client.Components.Base;

namespace Kokenz.Test.WebClient;

public class AccordionTests : BunitContext
{
    [Fact]
    public void AppliesInitialOpenIndex()
    {
        var items = new[]
        {
            BuildItem("One", "First"),
            BuildItem("Two", "Second"),
            BuildItem("Three", "Third")
        };

        var cut = Render<Accordion>(parameters => parameters
            .Add(p => p.Items, items)
            .Add(p => p.InitialOpenIndex, 1)
            .Add(p => p.Id, "test-accordion"));

        var accordionItems = cut.FindAll(".accordion-item");
        accordionItems[1].ClassList.ShouldContain("active-accordion");
        accordionItems[0].ClassList.ShouldNotContain("active-accordion");
        accordionItems[2].ClassList.ShouldNotContain("active-accordion");
    }

    [Fact]
    public void ClickingHeaderOpensClickedItem()
    {
        var items = new[]
        {
            BuildItem("One", "First"),
            BuildItem("Two", "Second"),
            BuildItem("Three", "Third")
        };

        var cut = Render<Accordion>(parameters => parameters
            .Add(p => p.Items, items)
            .Add(p => p.Id, "click-accordion"));

        var headers = cut.FindAll(".accordion-header button");
        headers[1].Click();

        var accordionItems = cut.FindAll(".accordion-item");
        accordionItems[1].ClassList.ShouldContain("active-accordion");
        accordionItems[0].ClassList.ShouldNotContain("active-accordion");
    }

    [Fact]
    public void ClickingOpenHeaderCollapsesItem()
    {
        var items = new[]
        {
            BuildItem("One", "First"),
            BuildItem("Two", "Second")
        };

        var cut = Render<Accordion>(parameters => parameters
            .Add(p => p.Items, items)
            .Add(p => p.Id, "collapse-accordion"));

        var headers = cut.FindAll(".accordion-header button");
        headers[0].Click();

        var accordionItems = cut.FindAll(".accordion-item");
        accordionItems[0].ClassList.ShouldNotContain("active-accordion");
    }

    private static AccordionItem BuildItem(string title, string content)
        => new(title, builder => builder.AddContent(0, content));
}
