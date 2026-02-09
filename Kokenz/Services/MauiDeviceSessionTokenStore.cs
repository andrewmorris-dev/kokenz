using Kokenz.Shared.Services;
using Microsoft.Maui.Storage;

namespace Kokenz.Services;

public sealed class MauiDeviceSessionTokenStore : IDeviceSessionTokenStore
{
    private const string TokenKey = "kokenz.device_session.token";

    public MauiDeviceSessionTokenStore()
    {
        var token = Preferences.Default.Get(TokenKey, string.Empty);
        Token = string.IsNullOrWhiteSpace(token) ? null : token.Trim();
    }

    public string? Token { get; private set; }

    public Task SetAsync(string? token, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            Token = null;
            Preferences.Default.Remove(TokenKey);
            return Task.CompletedTask;
        }

        Token = token.Trim();
        Preferences.Default.Set(TokenKey, Token);
        return Task.CompletedTask;
    }
}

