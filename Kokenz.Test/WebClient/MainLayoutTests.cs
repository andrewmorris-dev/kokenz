using Bunit;
using Kokenz.Web.Client.Components.Base;
using Kokenz.Web.Client.Layout;
using Microsoft.AspNetCore.Components;
using Xunit;

namespace Kokenz.Test.WebClient;

public class MainLayoutTests : WebClientTestContext
{
    [Fact]
    public void RendersBodyAndLayoutComponents()
    {
        JSInterop.Mode = JSRuntimeMode.Strict;
        var module = JSInterop.SetupModule("/js/scroll.js");
        module.Setup<int>("enableScrollReveal", _ => true).SetResult(1);
        module.SetupVoid("markHydrated", _ => true).SetVoidResult();
        module.SetupVoid("unobserveVisibility", _ => true).SetVoidResult();

        RenderFragment body = builder => builder.AddContent(0, "Body content");
        var cut = RenderWithAuth<MainLayout>(parameters => parameters
            .Add(p => p.Body, body));

        cut.Find("main").TextContent.ShouldContain("Body content");
        cut.FindComponent<Header>();
        cut.FindComponent<Footer>();
        cut.FindComponent<ScrollReveal>();
    }
}
