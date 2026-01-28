using Kokenz.Shared.Services;

namespace Kokenz.Web.Client.Services;

public sealed class WebClientAppAuthService : IAppAuthService
{
    public bool IsAuthenticated => false;
    public string? UserDisplayName => null;

    public event Action? AuthenticationStateChanged
    {
        add { }
        remove { }
    }

    public Task<bool> BeginSignInAsync(string? returnUrl = null, CancellationToken cancellationToken = default)
        => Task.FromResult(false);

    public Task<bool> SignInAsync(string email, string password, CancellationToken cancellationToken = default)
        => Task.FromResult(false);

    public Task SignOutAsync(CancellationToken cancellationToken = default)
        => Task.CompletedTask;
}
