using System.Threading;
using System.Threading.Tasks;

namespace Kokenz.Shared.Services;

public interface IDeviceSessionTokenStore
{
    string? Token { get; }

    Task SetAsync(string? token, CancellationToken cancellationToken = default);
}

public sealed class NullDeviceSessionTokenStore : IDeviceSessionTokenStore
{
    public string? Token => null;

    public Task SetAsync(string? token, CancellationToken cancellationToken = default)
        => Task.CompletedTask;
}

