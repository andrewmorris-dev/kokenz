using System.Security.Claims;
using Bunit;
using Kokenz.Shared.Services;
using Kokenz.Test.Helpers;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;

namespace Kokenz.Test.WebClient;

public abstract class WebClientTestContext : BunitContext
{
    protected WebClientTestContext()
    {
        Services.AddAuthorizationCore();
        Services.AddScoped<AuthenticationStateProvider, TestAuthStateProvider>();
        Services.AddSingleton<IAuthorizationService, TestAuthorizationService>();
        Services.AddSingleton<INotificationService, NoopNotificationService>();
    }

    protected IRenderedComponent<TComponent> RenderWithAuth<TComponent>(
        Action<ComponentParameterCollectionBuilder<TComponent>>? parameters = null)
        where TComponent : IComponent
    {
        var wrapper = Render<CascadingAuthenticationState>(builder =>
        {
            if (parameters is null)
            {
                builder.AddChildContent<TComponent>();
            }
            else
            {
                builder.AddChildContent(parameters);
            }
        });

        return wrapper.FindComponent<TComponent>();
    }

    private sealed class TestAuthStateProvider : AuthenticationStateProvider
    {
        public override Task<AuthenticationState> GetAuthenticationStateAsync()
        {
            var identity = new ClaimsIdentity();
            var principal = new ClaimsPrincipal(identity);
            return Task.FromResult(new AuthenticationState(principal));
        }
    }

    private sealed class TestAuthorizationService : IAuthorizationService
    {
        public Task<AuthorizationResult> AuthorizeAsync(
            ClaimsPrincipal user,
            object? resource,
            IEnumerable<IAuthorizationRequirement> requirements)
            => Task.FromResult(user.Identity?.IsAuthenticated == true
                ? AuthorizationResult.Success()
                : AuthorizationResult.Failed());

        public Task<AuthorizationResult> AuthorizeAsync(
            ClaimsPrincipal user,
            object? resource,
            string policyName)
            => Task.FromResult(user.Identity?.IsAuthenticated == true
                ? AuthorizationResult.Success()
                : AuthorizationResult.Failed());
    }
}
