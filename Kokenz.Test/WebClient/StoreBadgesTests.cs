using Bunit;
using Kokenz.Web.Client.Components.Base;
using Xunit;

namespace Kokenz.Test.WebClient;

public class StoreBadgesTests : BunitContext
{
    [Fact]
    public void RendersLinksWithCustomClassesAndHrefs()
    {
        var cut = Render<StoreBadges>(parameters => parameters
            .Add(p => p.WrapperClass, "wrapper")
            .Add(p => p.LinkClass, "link")
            .Add(p => p.AppStoreHref, "https://apps.example/app")
            .Add(p => p.PlayStoreHref, "https://apps.example/play"));

        var wrapper = cut.Find("div");
        wrapper.ClassList.ShouldContain("wrapper");

        var links = cut.FindAll("a");
        links.Count.ShouldBe(2);
        links[0].GetAttribute("href").ShouldBe("https://apps.example/app");
        links[1].GetAttribute("href").ShouldBe("https://apps.example/play");
        links[0].ClassList.ShouldContain("link");
        links[1].ClassList.ShouldContain("link");
    }
}
