using Bunit;
using Kokenz.Shared.Layout;
using Kokenz.Shared.Pages;
using Kokenz.Shared.Services;
using Kokenz.Test.Helpers;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Kokenz.Test.Shared;

public class SharedPagesTests : BunitContext
{
    public SharedPagesTests()
    {
        Services.AddSingleton<INotificationService, NoopNotificationService>();
    }

    [Fact]
    public void MainLayoutRendersBodyAndNav()
    {
        RenderFragment body = builder => builder.AddMarkupContent(0, "<p>Body</p>");
        var cut = Render<MainLayout>(parameters => parameters.Add(p => p.Body, body));

        cut.Find("article.content").TextContent.ShouldContain("Body");
        cut.Find(".navbar-brand").TextContent.ShouldBe("Kokenz");
    }

    [Fact]
    public void HomeShowsFormFactorAndPlatform()
    {
        Services.AddSingleton<IFormFactor>(new StubFormFactor("Desktop", "Mac"));

        var cut = Render<Home>();

        cut.Markup.ShouldContain("Hello, world!");
        cut.Markup.ShouldContain("Desktop");
        cut.Markup.ShouldContain("Mac");
    }

    [Fact]
    public void CounterIncrementsWhenClicked()
    {
        var cut = Render<Counter>();

        cut.Find("p[role='status']").TextContent.ShouldContain("0");

        cut.Find("button").Click();

        cut.Find("p[role='status']").TextContent.ShouldContain("1");
    }

    [Fact]
    public void WeatherRendersLoadingThenTable()
    {
        var cut = Render<Weather>();

        cut.Find("em").TextContent.ShouldBe("Loading...");

        cut.WaitForAssertion(() =>
            cut.FindAll("tbody tr").Count.ShouldBe(5));
    }

    private sealed class StubFormFactor : IFormFactor
    {
        private readonly string _formFactor;
        private readonly string _platform;

        public StubFormFactor(string formFactor, string platform)
        {
            _formFactor = formFactor;
            _platform = platform;
        }

        public string GetFormFactor() => _formFactor;

        public string GetPlatform() => _platform;
    }
}
