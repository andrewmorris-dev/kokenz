namespace Kokenz.Web.Platform.Core.Services;

/// <summary>
/// Resolves the current application's base URL for building absolute links.
/// </summary>
public interface IBaseUrlResolver
{
    string? ResolveBaseUrl();
}
