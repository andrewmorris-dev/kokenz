using System.Net.Http;
using Kokenz.Shared.Services;

namespace Kokenz.Services;

public sealed class DeviceSessionHeaderHandler(IDeviceSessionTokenStore tokenStore) : DelegatingHandler
{
    private const string HeaderName = "X-Kokenz-Device-Session";

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var token = tokenStore.Token;
        if (!string.IsNullOrWhiteSpace(token) && !request.Headers.Contains(HeaderName))
        {
            request.Headers.TryAddWithoutValidation(HeaderName, token);
        }

        return base.SendAsync(request, cancellationToken);
    }
}

