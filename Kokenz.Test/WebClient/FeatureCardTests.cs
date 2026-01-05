using Bunit;
using Kokenz.Web.Client.Components.Base;
using Xunit;

namespace Kokenz.Test.WebClient;

public class FeatureCardTests : BunitContext
{
    [Fact]
    public void IncludesOuterClassInWrapper()
    {
        var cut = Render<FeatureCard>(parameters => parameters
            .Add(p => p.OuterClass, "extra")
            .Add(p => p.Title, "Title")
            .Add(p => p.Description, "Description"));

        var wrapper = cut.Find("div");
        wrapper.ClassList.ShouldContain("extra");
    }

    [Fact]
    public void RendersBadgeWhenIsNew()
    {
        var cut = Render<FeatureCard>(parameters => parameters
            .Add(p => p.IsNew, true)
            .Add(p => p.BadgeText, "New")
            .Add(p => p.Title, "Title")
            .Add(p => p.Description, "Description"));

        var badge = cut.Find("span.position-absolute");
        badge.TextContent.Trim().ShouldBe("New");
    }
}
