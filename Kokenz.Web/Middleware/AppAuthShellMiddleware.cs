using Duende.IdentityServer.Models;
using Duende.IdentityServer.Services;
using Kokenz.Shared.Auth;
using Kokenz.Web.Modules.Auth.Options;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;

namespace Kokenz.Web.Middleware;

public sealed class AppAuthShellMiddleware(RequestDelegate next)
{
    private static readonly PathString AccountPath = new("/Account");
    private static readonly PathString ConnectPath = new("/connect");
    private static readonly PathString ApiPath = new("/api");

    public async Task InvokeAsync(
        HttpContext context,
        IIdentityServerInteractionService interactionService,
        IOptions<AuthOptions> authOptions)
    {
        if (TryGetReturnUrl(context.Request, out var returnUrl))
        {
            var authContext = await interactionService.GetAuthorizationContextAsync(returnUrl);
            if (IsAppClient(authContext, authOptions.Value.AppClient.ClientId))
            {
                EnableAppMode(context);
            }
        }

        if (IsAppMode(context) && ShouldBlock(context.Request))
        {
            var target = context.User.Identity?.IsAuthenticated == true
                ? "/Account/Manage"
                : "/Account/Login";
            context.Response.Redirect(target, permanent: false);
            return;
        }

        await next(context);
    }

    private static bool TryGetReturnUrl(HttpRequest request, out string returnUrl)
    {
        returnUrl = string.Empty;

        if (request.Query.TryGetValue("returnUrl", out var lower) && !StringValues.IsNullOrEmpty(lower))
        {
            returnUrl = lower.ToString();
            return true;
        }

        if (request.Query.TryGetValue("ReturnUrl", out var upper) && !StringValues.IsNullOrEmpty(upper))
        {
            returnUrl = upper.ToString();
            return true;
        }

        return false;
    }

    private static bool IsAppClient(AuthorizationRequest? authContext, string? appClientId)
    {
        if (authContext?.Client?.ClientId is null)
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(appClientId))
        {
            return false;
        }

        return string.Equals(authContext.Client.ClientId, appClientId, StringComparison.Ordinal);
    }

    private static void EnableAppMode(HttpContext context)
    {
        context.Items[AppUiMode.ItemKey] = true;

        if (context.Request.Cookies.TryGetValue(AppUiMode.CookieName, out var existing)
            && string.Equals(existing, AppUiMode.CookieValue, StringComparison.Ordinal))
        {
            return;
        }

        var options = new CookieOptions
        {
            HttpOnly = true,
            IsEssential = true,
            SameSite = SameSiteMode.Lax,
            Secure = context.Request.IsHttps,
            MaxAge = TimeSpan.FromMinutes(10)
        };

        context.Response.Cookies.Append(AppUiMode.CookieName, AppUiMode.CookieValue, options);
    }

    private static bool IsAppMode(HttpContext context)
    {
        if (context.Items.TryGetValue(AppUiMode.ItemKey, out var value) && value is true)
        {
            return true;
        }

        return context.Request.Cookies.TryGetValue(AppUiMode.CookieName, out var cookieValue)
               && string.Equals(cookieValue, AppUiMode.CookieValue, StringComparison.Ordinal);
    }

    private static bool ShouldBlock(HttpRequest request)
    {
        if (!HttpMethods.IsGet(request.Method))
        {
            return false;
        }

        if (request.Path.StartsWithSegments(AccountPath)
            || request.Path.StartsWithSegments(ConnectPath)
            || request.Path.StartsWithSegments(ApiPath))
        {
            return false;
        }

        if (Path.HasExtension(request.Path))
        {
            return false;
        }

        if (!AcceptsHtml(request.Headers.Accept))
        {
            return false;
        }

        return true;
    }

    private static bool AcceptsHtml(StringValues acceptHeader)
    {
        if (StringValues.IsNullOrEmpty(acceptHeader))
        {
            return true;
        }

        return acceptHeader.ToString().Contains("text/html", StringComparison.OrdinalIgnoreCase);
    }
}
