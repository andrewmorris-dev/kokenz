using Microsoft.Extensions.Primitives;

namespace Kokenz.Web.Platform.Core.Identity;

public interface IDeviceSessionTokenResolver
{
    string? ResolveToken();
}

public sealed class DeviceSessionTokenResolver(
    IHttpContextAccessor httpContextAccessor,
    IDeviceSessionTokenAccessor tokenAccessor) : IDeviceSessionTokenResolver
{
    public string? ResolveToken()
    {
        var httpContext = httpContextAccessor.HttpContext;
        if (httpContext is not null)
        {
            if (httpContext.Request.Headers.TryGetValue(DeviceSessionToken.Header.Name, out StringValues headerValue))
            {
                var headerToken = headerValue.ToString();
                if (!string.IsNullOrWhiteSpace(headerToken))
                {
                    return headerToken.Trim();
                }
            }

            if (httpContext.Request.Cookies.TryGetValue(DeviceSessionToken.Cookie.Name, out var cookieToken) &&
                !string.IsNullOrWhiteSpace(cookieToken))
            {
                return cookieToken.Trim();
            }
        }

        return string.IsNullOrWhiteSpace(tokenAccessor.Token) ? null : tokenAccessor.Token.Trim();
    }
}

