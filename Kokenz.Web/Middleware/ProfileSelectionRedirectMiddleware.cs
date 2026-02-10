using Kokenz.Shared.App.Profiles;
using Kokenz.Shared.Results;
using Kokenz.Web.Modules.Auth.Options;
using Kokenz.Web.Platform.Core.Identity;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;

namespace Kokenz.Web.Middleware;

/// <summary>
/// Opportunistically skips the interactive /profiles UI when the active profile is already known.
/// </summary>
/// <remarks>
/// This middleware only runs for top-level GET navigations to <c>/profiles</c> that include a <c>returnUrl</c>.
/// It is designed for post-auth redirect flows where we route through /profiles to establish/refresh the
/// device-session cookie, then continue to the requested destination.
/// </remarks>
public sealed class ProfileSelectionRedirectMiddleware(RequestDelegate next)
{
    private static readonly PathString ProfilesPath = new("/profiles");

    public async Task InvokeAsync(
        HttpContext context,
        IProfileService profileService,
        IProfileSessionService profileSessionService,
        IOptions<AuthOptions> authOptions)
    {
        if (!ShouldAttempt(context))
        {
            await next(context);
            return;
        }

        var resolvedReturnUrl = ResolveReturnUrlOrDefault(context.Request);
        if (resolvedReturnUrl.StartsWith("/profiles", StringComparison.OrdinalIgnoreCase))
        {
            await next(context);
            return;
        }

        var result = await profileService.GetProfilesAsync(
            forceRefresh: false,
            cancellationToken: context.RequestAborted);

        if (!result.TryGetValue(out var list))
        {
            await next(context);
            return;
        }

        // If there is exactly one selectable profile and none is selected yet, auto-select it.
        if (!list.ActiveProfileId.HasValue && list.Profiles.Count == 1)
        {
            var only = list.Profiles[0];
            var canAutoSelect =
                only.IsActive
                && only.SyncStatus == SyncStatus.Synced
                && !only.RequiresPin
                && !only.IsPinLocked;

            if (canAutoSelect)
            {
                var selection = await profileSessionService.SelectProfileAsync(
                    only.Id,
                    pin: null,
                    cancellationToken: context.RequestAborted);

                if (selection.IsSuccess
                    && selection.Value is { } value
                    && !string.IsNullOrWhiteSpace(value.DeviceSessionToken))
                {
                    AppendDeviceSessionCookie(
                        context,
                        value.DeviceSessionToken,
                        cookieDays: authOptions.Value.DeviceSession.CookieDays);

                    context.Response.Redirect(CombinePathBase(context.Request.PathBase, resolvedReturnUrl), permanent: false);
                    return;
                }
            }
        }

        await next(context);
    }

    private static bool ShouldAttempt(HttpContext context)
    {
        if (!HttpMethods.IsGet(context.Request.Method))
        {
            return false;
        }

        if (!context.User.Identity?.IsAuthenticated ?? true)
        {
            return false;
        }

        if (!context.Request.Path.Equals(ProfilesPath, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (Path.HasExtension(context.Request.Path))
        {
            return false;
        }

        if (!AcceptsHtml(context.Request.Headers.Accept))
        {
            return false;
        }

        if (!HasReturnUrl(context.Request))
        {
            return false;
        }

        // Avoid changing state (creating a device session selection) on cross-site navigations.
        if (IsCrossSiteNavigation(context.Request))
        {
            return false;
        }

        return true;
    }

    private static bool HasReturnUrl(HttpRequest request)
    {
        return request.Query.ContainsKey("returnUrl") || request.Query.ContainsKey("ReturnUrl");
    }

    private static bool IsCrossSiteNavigation(HttpRequest request)
    {
        if (!request.Headers.TryGetValue("Sec-Fetch-Site", out var fetchSite))
        {
            return false;
        }

        return string.Equals(fetchSite.ToString(), "cross-site", StringComparison.OrdinalIgnoreCase);
    }

    private static bool AcceptsHtml(StringValues acceptHeader)
    {
        if (StringValues.IsNullOrEmpty(acceptHeader))
        {
            return true;
        }

        return acceptHeader.ToString().Contains("text/html", StringComparison.OrdinalIgnoreCase);
    }

    private static string ResolveReturnUrlOrDefault(HttpRequest request)
    {
        string? returnUrl = null;

        if (request.Query.TryGetValue("returnUrl", out var lower) && !StringValues.IsNullOrEmpty(lower))
        {
            returnUrl = lower.ToString();
        }
        else if (request.Query.TryGetValue("ReturnUrl", out var upper) && !StringValues.IsNullOrEmpty(upper))
        {
            returnUrl = upper.ToString();
        }

        if (string.IsNullOrWhiteSpace(returnUrl) || string.Equals(returnUrl, "/", StringComparison.Ordinal))
        {
            return "/app";
        }

        if (Uri.TryCreate(returnUrl, UriKind.Absolute, out var absolute))
        {
            return absolute.PathAndQuery;
        }

        if (!Uri.IsWellFormedUriString(returnUrl, UriKind.Relative))
        {
            return "/app";
        }

        return returnUrl.StartsWith("/", StringComparison.Ordinal) ? returnUrl : "/" + returnUrl;
    }

    private static string CombinePathBase(PathString pathBase, string pathAndQuery)
    {
        if (!pathBase.HasValue)
        {
            return pathAndQuery;
        }

        return $"{pathBase}{pathAndQuery}";
    }

    private static void AppendDeviceSessionCookie(
        HttpContext context,
        string token,
        int cookieDays)
    {
        var options = new CookieOptions
        {
            HttpOnly = true,
            Secure = context.Request.IsHttps,
            SameSite = SameSiteMode.Lax,
            IsEssential = true,
            Path = "/"
        };

        if (cookieDays > 0)
        {
            options.Expires = DateTimeOffset.UtcNow.AddDays(cookieDays);
        }

        context.Response.Cookies.Append(DeviceSessionToken.Cookie.Name, token, options);
    }
}
