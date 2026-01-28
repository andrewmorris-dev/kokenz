using System;
using System.Threading;
using System.Threading.Tasks;

namespace Kokenz.Shared.Services;

public interface IAppAuthService
{
    bool IsAuthenticated { get; }
    string? UserDisplayName { get; }
    event Action? AuthenticationStateChanged;

    Task<bool> BeginSignInAsync(string? returnUrl = null, CancellationToken cancellationToken = default);
    Task<bool> SignInAsync(string email, string password, CancellationToken cancellationToken = default);
    Task SignOutAsync(CancellationToken cancellationToken = default);
}
