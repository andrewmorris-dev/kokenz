using Bunit;
using Kokenz.Web.Client.Layout;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Kokenz.Test.WebClient;

public class HeaderTests : BunitContext
{
    [Fact]
    public void ToggleButtonShowsAndHidesMenu()
    {
        var cut = Render<Header>();

        var navMenu = cut.Find("#navbarNav");
        navMenu.ClassList.ShouldNotContain("show");

        cut.Find("button.navbar-toggler").Click();

        navMenu = cut.Find("#navbarNav");
        navMenu.ClassList.ShouldContain("show");

        cut.Find("button.navbar-toggler").Click();

        navMenu = cut.Find("#navbarNav");
        navMenu.ClassList.ShouldNotContain("show");
    }

    [Fact]
    public void NavLinkClickClosesMenu()
    {
        var cut = Render<Header>();

        cut.Find("button.navbar-toggler").Click();
        cut.Find("#navbarNav").ClassList.ShouldContain("show");

        cut.Find("a.nav-link").Click();

        cut.Find("#navbarNav").ClassList.ShouldNotContain("show");
    }

    [Fact]
    public void NavigationChangeClosesMenu()
    {
        var cut = Render<Header>();

        cut.Find("button.navbar-toggler").Click();
        cut.Find("#navbarNav").ClassList.ShouldContain("show");

        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("/new-location");

        cut.WaitForAssertion(() =>
            cut.Find("#navbarNav").ClassList.ShouldNotContain("show"));
    }
}
