using System.Security.Claims;
using Kokenz.Shared.Services;
using Microsoft.AspNetCore.Components.Authorization;

namespace Kokenz.Services;

public sealed class AppAuthenticationStateProvider : AuthenticationStateProvider, IDisposable
{
    private const string AuthenticationType = "Kokenz.App";
    private readonly IAppAuthService _authService;

    public AppAuthenticationStateProvider(IAppAuthService authService)
    {
        _authService = authService;
        _authService.AuthenticationStateChanged += HandleAuthenticationStateChanged;
    }

    public override Task<AuthenticationState> GetAuthenticationStateAsync()
        => Task.FromResult(BuildAuthenticationState());

    private AuthenticationState BuildAuthenticationState()
    {
        if (!_authService.IsAuthenticated)
        {
            return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()));
        }

        var identity = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.Name, _authService.UserDisplayName ?? "User")
        }, AuthenticationType);

        return new AuthenticationState(new ClaimsPrincipal(identity));
    }

    private void HandleAuthenticationStateChanged()
    {
        NotifyAuthenticationStateChanged(Task.FromResult(BuildAuthenticationState()));
    }

    public void Dispose()
    {
        _authService.AuthenticationStateChanged -= HandleAuthenticationStateChanged;
    }
}
