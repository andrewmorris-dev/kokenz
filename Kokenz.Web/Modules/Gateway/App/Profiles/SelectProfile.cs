using FluentValidation;
using Kokenz.Shared.App.Profiles;
using Kokenz.Web.Modules.Auth.App.Problems;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Kokenz.Web.Platform.Core.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using SharedSelectProfile = Kokenz.Web.Shared.Auth.Profiles.SelectProfile;

namespace Kokenz.Web.Modules.Gateway.App.Profiles;

internal sealed class SelectProfile
{
    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/gateway/profiles/select", async (
                    HttpRequest request,
                    HttpResponse response,
                    HandlerInvoker handler,
                    IOptions<Kokenz.Web.Modules.Auth.Options.AuthOptions> authOptions,
                    CancellationToken cancellationToken) =>
                {
                    var form = await request.ReadFormAsync(cancellationToken);

                    var selectionPath = NormalizeSelectionPath(form["selectionPath"].ToString());
                    var returnUrl = NormalizeReturnUrl(form["returnUrl"].ToString());
                    var profileIdValue = form["profileId"].ToString();
                    var pin = NormalizePin(form["pin"].ToString());

                    if (!Guid.TryParse(profileIdValue, out var profileId))
                    {
                        return Results.Redirect(
                            BuildFailureRedirect(selectionPath, returnUrl, ProfileSelectionErrors.ProfileInvalid, null),
                            permanent: false);
                    }

                    try
                    {
                        var selection = await handler.Execute<SharedSelectProfile.Request, SharedSelectProfile.Response>(
                            new SharedSelectProfile.Request(profileId, pin),
                            cancellationToken);

                        response.Cookies.Append(
                            DeviceSessionToken.Cookie.Name,
                            selection.DeviceSessionToken,
                            new CookieOptions
                            {
                                HttpOnly = true,
                                Secure = request.IsHttps,
                                SameSite = SameSiteMode.Lax,
                                IsEssential = true,
                                Path = "/",
                                Expires = DateTimeOffset.UtcNow.AddDays(authOptions.Value.DeviceSession.CookieDays)
                            });

                        return Results.Redirect(returnUrl ?? "/app", permanent: false);
                    }
                    catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                    {
                        throw;
                    }
                    catch (Exception ex)
                    {
                        var error = MapError(ex);
                        return Results.Redirect(
                            BuildFailureRedirect(selectionPath, returnUrl, error, profileId),
                            permanent: false);
                    }
                })
                .WithModuleName<SelectProfile>()
                .WithTags("Gateway")
                .RequireAuthorization();
        }

        private static string? NormalizePin(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            return value.Trim();
        }

        private static string NormalizeSelectionPath(string? value)
        {
            if (string.Equals(value, "/app/profiles", StringComparison.OrdinalIgnoreCase))
            {
                return "/app/profiles";
            }

            return "/profiles";
        }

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

        private static string BuildFailureRedirect(string selectionPath, string? returnUrl, string error, Guid? profileId)
        {
            var query = new Dictionary<string, string?>(StringComparer.Ordinal)
            {
                ["error"] = error
            };

            if (!string.IsNullOrWhiteSpace(returnUrl))
            {
                query["returnUrl"] = returnUrl;
            }

            if (profileId is { } id)
            {
                query["profileId"] = id.ToString("D");
            }

            return QueryHelpers.AddQueryString(selectionPath, query);
        }

        private static string MapError(Exception ex)
            => ex switch
            {
                ParentPinRequiredException => ProfileSelectionErrors.PinRequired,
                InvalidParentPinException => ProfileSelectionErrors.PinInvalid,
                PinLockedException => ProfileSelectionErrors.PinLocked,
                ParentPinNotSetException => ProfileSelectionErrors.PinNotSet,
                ProfileNotFoundException => ProfileSelectionErrors.ProfileNotFound,
                ProfileInactiveException => ProfileSelectionErrors.ProfileInactive,
                ValidationException => ProfileSelectionErrors.PinInvalidFormat,
                _ => ProfileSelectionErrors.SelectFailed
            };
    }
}
