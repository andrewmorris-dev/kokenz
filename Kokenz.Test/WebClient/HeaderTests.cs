using System.Security.Claims;
using Bunit;
using Kokenz.Web.Client.Layout;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Kokenz.Test.WebClient;

public class HeaderTests : WebClientTestContext
{
    [Fact]
    public void ToggleButtonShowsAndHidesMenu()
    {
        var cut = RenderWithAuth<Header>();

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
        var cut = RenderWithAuth<Header>();

        cut.Find("button.navbar-toggler").Click();
        cut.Find("#navbarNav").ClassList.ShouldContain("show");

        cut.Find("a.nav-link").Click();

        cut.Find("#navbarNav").ClassList.ShouldNotContain("show");
    }

    [Fact]
    public void NavigationChangeClosesMenu()
    {
        var cut = RenderWithAuth<Header>();

        cut.Find("button.navbar-toggler").Click();
        cut.Find("#navbarNav").ClassList.ShouldContain("show");

        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("/new-location");

        cut.WaitForAssertion(() =>
            cut.Find("#navbarNav").ClassList.ShouldNotContain("show"));
    }

    [Fact]
    public void AccountMenuRendersToggleAndLinksForAuthenticatedUser()
    {
        Services.AddScoped<AuthenticationStateProvider>(_ =>
            new StaticAuthStateProvider("user@kokenz.com"));

        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("/Account/Manage");

        var cut = RenderWithAuth<Header>();

        var toggle = cut.Find("button.navbar-toggler[data-menu-toggle=\"account\"]");
        toggle.GetAttribute("data-menu-target").ShouldBe("#navbarNav");

        var navLinks = cut.Find("#navbarNav")
            .QuerySelectorAll("a.nav-link")
            .Select(link => link.GetAttribute("href"))
            .ToList();

        navLinks.ShouldContain("/Account/Manage");
        navLinks.ShouldContain("/Account/Manage/Email");
        navLinks.ShouldContain("/Account/Manage/ChangePassword");
    }

    private sealed class StaticAuthStateProvider : AuthenticationStateProvider
    {
        private readonly ClaimsPrincipal _principal;

        public StaticAuthStateProvider(string userName)
        {
            var identity = new ClaimsIdentity(
                new[] { new Claim(ClaimTypes.Name, userName) },
                "test-auth");
            _principal = new ClaimsPrincipal(identity);
        }

        public override Task<AuthenticationState> GetAuthenticationStateAsync()
            => Task.FromResult(new AuthenticationState(_principal));
    }
}
