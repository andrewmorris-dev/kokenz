using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Identity;
using Kokenz.Web.Modules.Auth.Data;

namespace Kokenz.Web.Components.Account;

internal sealed class IdentityRedirectManager(NavigationManager navigationManager)
{
    public const string StatusCookieName = "Identity.StatusMessage";

    // Web-host identity flows should always route through /profiles so the gateway can establish
    // the HttpOnly device-session cookie via a form POST before entering /app.
    private const string ProfileSelectionPath = "/profiles";

    private static readonly CookieBuilder StatusCookieBuilder = new()
    {
        SameSite = SameSiteMode.Strict,
        HttpOnly = true,
        IsEssential = true,
        MaxAge = TimeSpan.FromSeconds(5),
    };

    public void RedirectTo(string? uri)
    {
        RedirectTo(uri, forceLoad: false);
    }

    public void RedirectTo(string? uri, bool forceLoad)
    {
        uri ??= "";

        // Prevent open redirects.
        if (!Uri.IsWellFormedUriString(uri, UriKind.Relative))
        {
            uri = navigationManager.ToBaseRelativePath(uri);
        }

        navigationManager.NavigateTo(uri, forceLoad: forceLoad);
    }

    public void RedirectTo(string uri, Dictionary<string, object?> queryParameters)
    {
        var uriWithoutQuery = navigationManager.ToAbsoluteUri(uri).GetLeftPart(UriPartial.Path);
        var newUri = navigationManager.GetUriWithQueryParameters(uriWithoutQuery, queryParameters);
        RedirectTo(newUri);
    }

    public void RedirectToReturnUrl(string? returnUrl, string defaultUrl, bool forceLoad = false)
    {
        var target = string.IsNullOrWhiteSpace(returnUrl) || string.Equals(returnUrl, "/", StringComparison.Ordinal)
            ? defaultUrl
            : returnUrl;

        RedirectTo(target, forceLoad);
    }

    public void RedirectToProfileSelection(string? returnUrl, bool forceLoad = false)
    {
        var normalizedReturnUrl = NormalizeReturnUrl(returnUrl);
        var targetBase = ProfileSelectionPath;

        if (!string.IsNullOrWhiteSpace(normalizedReturnUrl))
        {
            var target = navigationManager.GetUriWithQueryParameters(
                targetBase,
                new Dictionary<string, object?> { ["returnUrl"] = normalizedReturnUrl });
            RedirectTo(target, forceLoad);
            return;
        }

        RedirectTo(targetBase, forceLoad);
    }

    public void RedirectToWithStatus(string uri, string message, HttpContext context, bool forceLoad = false)
    {
        context.Response.Cookies.Append(StatusCookieName, message, StatusCookieBuilder.Build(context));
        RedirectTo(uri, forceLoad);
    }

    private string CurrentPath => navigationManager.ToAbsoluteUri(navigationManager.Uri).GetLeftPart(UriPartial.Path);

    private static string? NormalizeReturnUrl(string? returnUrl)
    {
        if (string.IsNullOrWhiteSpace(returnUrl) || string.Equals(returnUrl, "/", StringComparison.Ordinal))
        {
            return null;
        }

        if (Uri.TryCreate(returnUrl, UriKind.Absolute, out var absolute))
        {
            return absolute.PathAndQuery;
        }

        if (!Uri.IsWellFormedUriString(returnUrl, UriKind.Relative))
        {
            return null;
        }

        return returnUrl.StartsWith("/", StringComparison.Ordinal) ? returnUrl : "/" + returnUrl;
    }

    public void RedirectToCurrentPage() => RedirectTo(CurrentPath, forceLoad: true);

    public void RedirectToCurrentPageWithStatus(string message, HttpContext context)
        => RedirectToWithStatus(CurrentPath, message, context, forceLoad: true);

    public void RedirectToInvalidUser(UserManager<AppUser> userManager, HttpContext context)
        => RedirectToWithStatus("Account/InvalidUser",
            $"Error: Unable to load user with ID '{userManager.GetUserId(context.User)}'.", context);
}

