using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Http;

namespace Kokenz.Web.Services;

public interface IBaseUrlResolver
{
    string? ResolveBaseUrl();
}

public sealed class BaseUrlResolver(
    IHttpContextAccessor httpContextAccessor,
    NavigationManager? navigationManager = null) : IBaseUrlResolver
{
    public string? ResolveBaseUrl()
    {
        var context = httpContextAccessor.HttpContext;
        if (context?.Request?.Host.HasValue == true)
        {
            return $"{context.Request.Scheme}://{context.Request.Host}";
        }

        var baseUri = navigationManager?.BaseUri;
        if (string.IsNullOrWhiteSpace(baseUri))
        {
            return null;
        }

        return baseUri.TrimEnd('/');
    }
}
