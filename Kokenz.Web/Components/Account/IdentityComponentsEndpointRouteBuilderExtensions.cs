using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Primitives;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Kokenz.Web.Components.Account;
using Kokenz.Web.Components.Account.Pages;
using Kokenz.Web.Components.Account.Pages.Manage;
using Kokenz.Web.Modules.Gateway.Services;
using Kokenz.Web.Modules.Auth.Data;
using Kokenz.Web.Modules.Auth.Options;
using Kokenz.Web.Platform.Core.Handler;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Identity;
using Kokenz.Web.Shared.Auth.Profiles;
using Kokenz.Web.Shared.Auth.Signup;
using Kokenz.Web.Shared.Billing.Checkout;

namespace Microsoft.AspNetCore.Routing;

internal static class IdentityComponentsEndpointRouteBuilderExtensions
{
    // These endpoints are required by the Identity Razor components defined in the /Components/Account/Pages directory of this project.
    public static IEndpointConventionBuilder MapAdditionalIdentityEndpoints(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var accountGroup = endpoints.MapGroup("/Account");

        accountGroup.MapPost("/PerformExternalLogin", (
            HttpContext context,
            [FromServices] SignInManager<AppUser> signInManager,
            [FromForm] string provider,
            [FromForm] string returnUrl,
            [FromForm] string? planKey,
            [FromForm] string? planInterval,
            [FromForm] string? planPriceId) =>
        {
            var query = new List<KeyValuePair<string, StringValues>>
            {
                new("ReturnUrl", returnUrl),
                new("Action", ExternalLogin.LoginCallbackAction)
            };

            if (!string.IsNullOrWhiteSpace(planKey))
            {
                query.Add(new("plan", planKey));
            }

            if (!string.IsNullOrWhiteSpace(planInterval))
            {
                query.Add(new("interval", planInterval));
            }

            if (!string.IsNullOrWhiteSpace(planPriceId))
            {
                query.Add(new("priceId", planPriceId));
            }

            var redirectUrl = UriHelper.BuildRelative(
                context.Request.PathBase,
                "/Account/ExternalLogin",
                QueryString.Create(query));

            var properties = signInManager.ConfigureExternalAuthenticationProperties(provider, redirectUrl);
            return TypedResults.Challenge(properties, [provider]);
        });

        accountGroup.MapPost("/Logout", async (
            ClaimsPrincipal user,
            [FromServices] SignInManager<AppUser> signInManager,
            [FromForm] string returnUrl) =>
        {
            await signInManager.SignOutAsync();
            return TypedResults.LocalRedirect($"~/{returnUrl}");
        });

        accountGroup.MapGet("/CheckoutComplete", async (
            HttpContext context,
            [FromServices] SignInManager<AppUser> signInManager,
            [FromServices] UserManager<AppUser> userManager,
            [FromServices] HandlerInvoker handler,
            [FromServices] ILoggerFactory loggerFactory,
            [FromServices] IOptions<AuthOptions> authOptions,
            [FromQuery(Name = "session_id")] string sessionId,
            [FromQuery] string? returnUrl) =>
        {
            if (string.IsNullOrWhiteSpace(sessionId))
            {
                SetStatusCookie(context, "Error: Checkout session id is required.");
                return TypedResults.LocalRedirect(BuildActivationRedirectUrl(null, null, null, null, returnUrl));
            }

            GetCheckoutSession.Response session;
            try
            {
                session = await handler.Execute<GetCheckoutSession.Request, GetCheckoutSession.Response>(
                    new GetCheckoutSession.Request(sessionId),
                    context.RequestAborted);
            }
            catch (Exception exception)
            {
                var problemMappers = context.RequestServices.GetServices<IExceptionProblemMapper>();
                var problem = GatewayResultMapper.FromException(exception, problemMappers, "Checkout lookup failed.");
                SetStatusCookie(context, problem.Detail ?? "Error: Unable to verify checkout.");
                return TypedResults.LocalRedirect(BuildActivationRedirectUrl(null, null, null, null, returnUrl));
            }

            if (!IsPaymentComplete(session))
            {
                SetStatusCookie(context, "Error: Payment is not complete yet.");
                return TypedResults.LocalRedirect(BuildActivationRedirectUrl(session, null, null, null, returnUrl));
            }

            if (!TryGetUserId(session.Metadata, out var userId))
            {
                SetStatusCookie(context, "Error: Checkout did not include a user id.");
                return TypedResults.LocalRedirect(BuildActivationRedirectUrl(session, null, null, null, returnUrl));
            }

            var user = await userManager.FindByIdAsync(userId.ToString("D"));
            if (user is null)
            {
                SetStatusCookie(context, "Error: Unable to load the user for this checkout.");
                return TypedResults.LocalRedirect(BuildActivationRedirectUrl(session, null, null, null, returnUrl));
            }

            try
            {
                await handler.Execute<SetAccountAccess.Request, SetAccountAccess.Response>(
                    new SetAccountAccess.Request(
                        user.Id,
                        AccountAccessStatus.Active,
                        "checkout-complete",
                        session.SessionId),
                    context.RequestAborted);
            }
            catch (Exception exception)
            {
                loggerFactory.CreateLogger("AccountCheckoutComplete")
                    .LogWarning(exception, "Failed to update account access after checkout completion.");
            }

            await signInManager.SignInAsync(user, isPersistent: false);

            // Handlers executed below rely on the authenticated principal in HttpContext for authorization + user context.
            // SignInAsync sets the auth cookie for subsequent requests, so we need to update the current HttpContext.User too.
            var principal = await signInManager.CreateUserPrincipalAsync(user);
            context.User = principal;

            var resolvedReturnUrl = ResolveReturnUrl(returnUrl);

            // Provision the new account owner's household + default owner profile (if missing).
            // This endpoint is the "paid plan" activation path, so we need the same provisioning done
            // during free-plan registration.
            CreateParentProfile.Response? provision = null;
            try
            {
                provision = await handler.Execute<
                    CreateParentProfile.Request,
                    CreateParentProfile.Response>(
                    new CreateParentProfile.Request(ProfileProvisioningDefaults.DefaultOwnerProfileName),
                    context.RequestAborted);
            }
            catch (Exception exception)
            {
                loggerFactory.CreateLogger("AccountCheckoutComplete")
                    .LogWarning(
                        exception,
                        "Failed to provision owner profile after checkout completion for user {UserId}.",
                        user.Id);
            }

            // Best-effort: auto-select the (new) owner profile so the user doesn't have to click through /profiles.
            // IMPORTANT: do not treat "a device-session cookie exists" as "a profile is selected" - that cookie can be stale
            // (e.g., a previous user on this browser). Use the server-side active profile id instead.
            Guid? activeProfileId = null;
            Kokenz.Web.Shared.Auth.Profiles.GetProfiles.Response? existingProfiles = null;
            try
            {
                existingProfiles = await handler.Execute<
                    Kokenz.Web.Shared.Auth.Profiles.GetProfiles.Request,
                    Kokenz.Web.Shared.Auth.Profiles.GetProfiles.Response>(
                    new Kokenz.Web.Shared.Auth.Profiles.GetProfiles.Request(),
                    context.RequestAborted);

                activeProfileId = existingProfiles.ActiveProfileId;
            }
            catch (Exception exception)
            {
                loggerFactory.CreateLogger("AccountCheckoutComplete")
                    .LogWarning(
                        exception,
                        "Failed to load current profile selection after checkout completion for user {UserId}.",
                        user.Id);
            }

            if (!activeProfileId.HasValue)
            {
                try
                {
                    Guid? targetProfile = null;

                    if (existingProfiles?.Profiles is { Count: 1 } list)
                    {
                        var only = list.First();
                        var canAutoSelect =
                            only.IsActive
                            && !only.RequiresPin
                            && !only.IsPinLocked;

                        if (canAutoSelect)
                        {
                            targetProfile = only.Id;
                        }
                    }
                    else if (existingProfiles is null && provision is not null)
                    {
                        targetProfile = provision.ProfileId;
                    }

                    if (targetProfile.HasValue)
                    {
                        var selection = await handler.Execute<
                            SelectProfile.Request,
                            SelectProfile.Response>(
                            new SelectProfile.Request(targetProfile.Value, Pin: null),
                            context.RequestAborted);

                        if (!string.IsNullOrWhiteSpace(selection.DeviceSessionToken))
                        {
                            context.Response.Cookies.Append(
                                DeviceSessionToken.Cookie.Name,
                                selection.DeviceSessionToken,
                                BuildDeviceSessionCookieOptions(context, authOptions.Value.DeviceSession.CookieDays));
                        }
                    }
                }
                catch (Exception exception)
                {
                    loggerFactory.CreateLogger("AccountCheckoutComplete")
                        .LogWarning(
                            exception,
                            "Failed to auto-select owner profile after checkout completion for user {UserId}.",
                            user.Id);
                }
            }

            // Route through /profiles so the user can select a profile (or the middleware can auto-select) before entering /app.
            var redirect = UriHelper.BuildRelative(
                context.Request.PathBase,
                "/profiles",
                QueryString.Create("returnUrl", resolvedReturnUrl));

            return TypedResults.LocalRedirect(redirect);
        });

        accountGroup.MapPost("/PasskeyCreationOptions", async (
            HttpContext context,
            [FromServices] UserManager<AppUser> userManager,
            [FromServices] SignInManager<AppUser> signInManager,
            [FromServices] IAntiforgery antiforgery) =>
        {
            await antiforgery.ValidateRequestAsync(context);

            var user = await userManager.GetUserAsync(context.User);
            if (user is null)
            {
                return Results.NotFound($"Unable to load user with ID '{userManager.GetUserId(context.User)}'.");
            }

            var userId = await userManager.GetUserIdAsync(user);
            var userName = await userManager.GetUserNameAsync(user) ?? "User";
            var optionsJson = await signInManager.MakePasskeyCreationOptionsAsync(new()
            {
                Id = userId,
                Name = userName,
                DisplayName = userName
            });
            return TypedResults.Content(optionsJson, contentType: "application/json");
        });

        accountGroup.MapPost("/PasskeyRequestOptions", async (
            HttpContext context,
            [FromServices] UserManager<AppUser> userManager,
            [FromServices] SignInManager<AppUser> signInManager,
            [FromServices] IAntiforgery antiforgery,
            [FromQuery] string? username) =>
        {
            await antiforgery.ValidateRequestAsync(context);

            var user = string.IsNullOrEmpty(username) ? null : await userManager.FindByNameAsync(username);
            var optionsJson = await signInManager.MakePasskeyRequestOptionsAsync(user);
            return TypedResults.Content(optionsJson, contentType: "application/json");
        });

        var manageGroup = accountGroup.MapGroup("/Manage").RequireAuthorization();

        manageGroup.MapPost("/LinkExternalLogin", async (
            HttpContext context,
            [FromServices] SignInManager<AppUser> signInManager,
            [FromForm] string provider) =>
        {
            // Clear the existing external cookie to ensure a clean login process
            await context.SignOutAsync(IdentityConstants.ExternalScheme);

            var redirectUrl = UriHelper.BuildRelative(
                context.Request.PathBase,
                "/Account/Manage/ExternalLogins",
                QueryString.Create("Action", ExternalLogins.LinkLoginCallbackAction));

            var properties = signInManager.ConfigureExternalAuthenticationProperties(provider, redirectUrl,
                signInManager.UserManager.GetUserId(context.User));
            return TypedResults.Challenge(properties, [provider]);
        });

        var loggerFactory = endpoints.ServiceProvider.GetRequiredService<ILoggerFactory>();
        var downloadLogger = loggerFactory.CreateLogger("DownloadPersonalData");

        manageGroup.MapPost("/DownloadPersonalData", async (
            HttpContext context,
            [FromServices] UserManager<AppUser> userManager,
            [FromServices] AuthenticationStateProvider authenticationStateProvider) =>
        {
            var user = await userManager.GetUserAsync(context.User);
            if (user is null)
            {
                return Results.NotFound($"Unable to load user with ID '{userManager.GetUserId(context.User)}'.");
            }

            var userId = await userManager.GetUserIdAsync(user);
            downloadLogger.LogInformation("User with ID '{UserId}' asked for their personal data.", userId);

            // Only include personal data for download
            var personalData = new Dictionary<string, string>();
            var personalDataProps = typeof(AppUser).GetProperties()
                .Where(prop => Attribute.IsDefined(prop, typeof(PersonalDataAttribute)));
            foreach (var p in personalDataProps)
            {
                personalData.Add(p.Name, p.GetValue(user)?.ToString() ?? "null");
            }

            var logins = await userManager.GetLoginsAsync(user);
            foreach (var l in logins)
            {
                personalData.Add($"{l.LoginProvider} external login provider key", l.ProviderKey);
            }

            personalData.Add("Authenticator Key", (await userManager.GetAuthenticatorKeyAsync(user))!);
            var fileBytes = JsonSerializer.SerializeToUtf8Bytes(personalData);

            context.Response.Headers.TryAdd("Content-Disposition", "attachment; filename=PersonalData.json");
            return TypedResults.File(fileBytes, contentType: "application/json", fileDownloadName: "PersonalData.json");
        });

        return accountGroup;
    }

    private static bool TryGetUserId(IReadOnlyDictionary<string, string>? metadata, out Guid userId)
    {
        userId = Guid.Empty;
        if (metadata is null)
        {
            return false;
        }

        return metadata.TryGetValue("user_id", out var value) &&
               Guid.TryParse(value, out userId);
    }

    private static bool IsPaymentComplete(GetCheckoutSession.Response session)
    {
        var status = session.Status ?? string.Empty;
        var paymentStatus = session.PaymentStatus ?? string.Empty;

        var isComplete = string.Equals(status, "complete", StringComparison.OrdinalIgnoreCase);
        var isPaid = string.Equals(paymentStatus, "paid", StringComparison.OrdinalIgnoreCase)
                     || string.Equals(paymentStatus, "no_payment_required", StringComparison.OrdinalIgnoreCase);

        return isComplete && isPaid;
    }

    private static string ResolveReturnUrl(string? returnUrl)
    {
        if (string.IsNullOrWhiteSpace(returnUrl) || returnUrl == "/")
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

    private static void SetStatusCookie(HttpContext context, string message)
    {
        context.Response.Cookies.Append(
            IdentityRedirectManager.StatusCookieName,
            message,
            new CookieOptions
            {
                SameSite = SameSiteMode.Strict,
                HttpOnly = true,
                IsEssential = true,
                MaxAge = TimeSpan.FromSeconds(5)
            });
    }

    private static CookieOptions BuildDeviceSessionCookieOptions(HttpContext context, int cookieDays)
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

        return options;
    }

    private static string BuildActivationRedirectUrl(
        GetCheckoutSession.Response? session,
        Guid? intentId,
        string? email,
        string? planKey,
        string? returnUrl)
    {
        var query = new Dictionary<string, string?>();

        if (session is not null && intentId is null)
        {
            intentId = TryGetGuidValue(session.Metadata, "signup_intent_id");
        }

        planKey ??= TryGetValue(session?.Metadata, "plan_key");
        var planInterval = TryGetValue(session?.Metadata, "plan_interval");
        var planPriceId = TryGetValue(session?.Metadata, "plan_price_id");

        if (intentId.HasValue)
        {
            query["intent"] = intentId.Value.ToString("D");
        }

        if (!string.IsNullOrWhiteSpace(email))
        {
            query["email"] = email;
        }

        if (!string.IsNullOrWhiteSpace(planKey))
        {
            query["plan"] = planKey;
        }

        if (!string.IsNullOrWhiteSpace(planInterval))
        {
            query["interval"] = planInterval;
        }

        if (!string.IsNullOrWhiteSpace(planPriceId))
        {
            query["priceId"] = planPriceId;
        }

        if (!string.IsNullOrWhiteSpace(returnUrl))
        {
            query["returnUrl"] = returnUrl;
        }

        if (query.Count == 0)
        {
            return "/Account/Activate";
        }

        var encoded = string.Join(
            "&",
            query.Select(item => $"{Uri.EscapeDataString(item.Key)}={Uri.EscapeDataString(item.Value ?? string.Empty)}"));

        return $"/Account/Activate?{encoded}";
    }

    private static Guid? TryGetGuidValue(IReadOnlyDictionary<string, string>? metadata, string key)
    {
        if (metadata is null)
        {
            return null;
        }

        return metadata.TryGetValue(key, out var value) && Guid.TryParse(value, out var parsed)
            ? parsed
            : null;
    }

    private static string? TryGetValue(IReadOnlyDictionary<string, string>? metadata, string key)
    {
        if (metadata is null)
        {
            return null;
        }

        return metadata.TryGetValue(key, out var value) ? value : null;
    }
}

