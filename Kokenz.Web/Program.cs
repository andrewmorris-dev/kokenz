using System.Security.Claims;
using System.Text;
using Kokenz.Shared.Services;
using Kokenz.Web.Client.State.Profiles;
using Kokenz.Web.Components.Account;
using Kokenz.Web.Components;
using Kokenz.Web.Options;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Domain.Exceptions;
using Kokenz.Web.Platform.Core.Module;
using Kokenz.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.WebUtilities;
using Kokenz.Web.Modules.Auth.Data;
using Kokenz.Web.Modules.Auth.Services;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddKokenz();

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    .AddInteractiveWebAssemblyComponents()
    .AddAuthenticationStateSerialization();
builder.Services.AddHttpClient();
builder.Services.AddTelerikBlazor();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<IdentityRedirectManager>();
builder.Services.AddScoped<AuthenticationStateProvider, IdentityRevalidatingAuthenticationStateProvider>();
builder.Services.AddScoped<CircuitHandler, DeviceSessionCircuitHandler>();

// Add device-specific services used by the Kokenz.Shared project
builder.Services.AddSingleton<IFormFactor, FormFactor>();
builder.Services.AddSingleton<IUiLayoutResolver, UiLayoutResolver>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IAppAuthService, WebAppAuthService>();
builder.Services.AddScoped<CreateProfileDialogState>();
builder.Services.AddScoped<ActiveProfileState>();

var app = builder.Build();

app.MapDefaultEndpoints();

// Configure the HTTP request pipeline.
ConfigureRequestPipeline(app);
app.UseMiddleware<ApiExceptionHandlingMiddleware>();
ConfigureRobotsTagHeader(app);
ConfigureAiCrawlerLogging(app);
app.UseAuthentication();
app.UseMiddleware<Kokenz.Web.Middleware.AppAuthShellMiddleware>();
app.UseIdentityServer();
app.UseAuthorization();
app.UseMiddleware<Kokenz.Web.Middleware.ProfileSelectionRedirectMiddleware>();
app.UseAntiforgery();
app.UseKokenz();

var sitemapRoutes = BuildSitemapRoutes();

MapRobotsEndpoint(app);
MapIndexNowKeyFile(app);
MapIndexNowSubmitEndpoint(app, sitemapRoutes);
MapSitemapEndpoint(app, sitemapRoutes);

app.MapStaticAssets();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(
        typeof(Kokenz.Shared._Imports).Assembly,
        typeof(Kokenz.Web.Client._Imports).Assembly);

app.MapAdditionalIdentityEndpoints();
MapTestSupportEndpoints(app);

await app.RunAsync();

static void ConfigureRequestPipeline(WebApplication app)
{
    if (app.Configuration.GetValue("Kokenz:Preview:UseForwardedHeaders", false))
    {
        var forwardedOptions = new ForwardedHeadersOptions
        {
            ForwardedHeaders = ForwardedHeaders.XForwardedFor
                               | ForwardedHeaders.XForwardedProto
                               | ForwardedHeaders.XForwardedHost
        };

        // Preview runs behind a local TLS terminator (tailscale serve), so trust forwarded headers.
        forwardedOptions.KnownIPNetworks.Clear();
        forwardedOptions.KnownProxies.Clear();
        app.UseForwardedHeaders(forwardedOptions);
    }

    if (app.Environment.IsDevelopment())
    {
        app.UseWebAssemblyDebugging();
    }
    else
    {
        app.UseExceptionHandler(new ExceptionHandlerOptions
        {
            ExceptionHandlingPath = "/Error",
            CreateScopeForErrors = true,
            StatusCodeSelector = exception => exception is ConcurrencyException
                ? StatusCodes.Status409Conflict
                : StatusCodes.Status500InternalServerError
        });
        // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
        app.UseHsts();
    }

    app.UseWhen(
        context => !context.Request.Path.StartsWithSegments("/api"),
        appBuilder => appBuilder.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true));
    app.UseHttpsRedirection();
}

static void ConfigureRobotsTagHeader(WebApplication app)
{
    if (app.Environment.IsProduction())
    {
        return;
    }

    app.Use(async (context, next) =>
    {
        context.Response.Headers.Append("X-Robots-Tag", "noindex, nofollow");
        await next();
    });
}

static void ConfigureAiCrawlerLogging(WebApplication app)
{
    if (!app.Configuration.GetValue<bool>("SeoLogging:LogAiCrawlerRequests"))
    {
        return;
    }

    var aiCrawlerUserAgentMarkers = new[]
    {
        "OAI-SearchBot",
        "GPTBot",
        "ChatGPT-User",
        "PerplexityBot",
        "Perplexity-User",
        "Claude-SearchBot",
        "ClaudeBot",
        "Claude-User",
        "Google-Extended"
    };

    app.Use(async (context, next) =>
    {
        LogAiCrawlerRequest(app.Logger, context, aiCrawlerUserAgentMarkers);
        await next();
    });
}

static void LogAiCrawlerRequest(ILogger logger, HttpContext context, IReadOnlyCollection<string> markers)
{
    if (!context.Request.Headers.TryGetValue("User-Agent", out var userAgent))
    {
        return;
    }

    var userAgentString = userAgent.ToString();
    if (!markers.Any(marker => userAgentString.Contains(marker, StringComparison.OrdinalIgnoreCase)))
    {
        return;
    }

    if (logger.IsEnabled(LogLevel.Information))
    {
        logger.LogInformation(
            "AI crawler request {UserAgent} {Method} {Path}",
            userAgentString,
            context.Request.Method,
            context.Request.Path);
    }
}

static string[] BuildSitemapRoutes() =>
[
    "/",
    "/about",
    "/features",
    "/how-it-works",
    "/token-system",
    "/privacy-and-kid-safety",
    "/privacy-policy",
    "/terms",
    "/faq",
    "/reviews",
    "/pricing",
    "/download",
    "/solutions",
    "/solutions/kids-goal-tracker",
    "/solutions/allowance-app-alternative",
    "/solutions/chore-chart-with-rewards",
    "/solutions/family-chore-app",
    "/solutions/token-reward-system-for-chores",
    "/resources",
    "/resources/how-to-stop-nagging-about-chores",
    "/resources/chore-list-by-age",
    "/resources/how-to-set-up-a-token-reward-system",
    "/resources/teach-kids-to-save-for-goals",
    "/resources/printable-chore-chart-template"
];

static void MapRobotsEndpoint(WebApplication app)
{
    app.MapGet("/robots.txt", (HttpContext context, IConfiguration configuration, IHostEnvironment env) =>
        Results.Text(BuildRobotsText(context, configuration, env), "text/plain"));
}

static string BuildRobotsText(HttpContext context, IConfiguration configuration, IHostEnvironment env)
{
    if (!env.IsProduction())
    {
        return "User-agent: *\nDisallow: /";
    }

    var baseUrl = GetBaseUrl(context);
    var disallowAiTraining = configuration.GetValue<bool?>("Robots:DisallowAiTraining") ?? true;
    var stringBuilder = new StringBuilder()
        .AppendLine("User-agent: *")
        .AppendLine("Allow: /")
        .AppendLine("")
        .AppendLine("# AI search inclusion bots are allowed under the rules above:")
        .AppendLine("# - OAI-SearchBot (ChatGPT search)")
        .AppendLine("# - PerplexityBot")
        .AppendLine("# - Claude-SearchBot")
        .AppendLine("")
        .AppendLine("# Private areas (defense-in-depth; should also be protected by auth)")
        .AppendLine("Disallow: /admin/")
        .AppendLine("Disallow: /account/")
        .AppendLine("Disallow: /api/private/")
        .AppendLine("Disallow: /indexnow/");

    if (disallowAiTraining)
    {
        AppendAiTrainingDisallow(stringBuilder);
    }

    stringBuilder
        .AppendLine("")
        .AppendLine($"Sitemap: {baseUrl}/sitemap.xml");

    return stringBuilder.ToString();
}

static void AppendAiTrainingDisallow(StringBuilder stringBuilder)
{
    stringBuilder
        .AppendLine("")
        .AppendLine("# AI training crawlers (separate from search inclusion)")
        .AppendLine("User-agent: GPTBot")
        .AppendLine("Disallow: /")
        .AppendLine("")
        .AppendLine("User-agent: ClaudeBot")
        .AppendLine("Disallow: /")
        .AppendLine("")
        .AppendLine("User-agent: Google-Extended")
        .AppendLine("Disallow: /");
}

static void MapIndexNowKeyFile(WebApplication app)
{
    var configuredIndexNowKey = app.Configuration["IndexNow:Key"];
    if (string.IsNullOrWhiteSpace(configuredIndexNowKey))
    {
        return;
    }

    app.MapGet($"/{configuredIndexNowKey}.txt", () => Results.Text(configuredIndexNowKey, "text/plain"));
}

static void MapIndexNowSubmitEndpoint(WebApplication app, string[] sitemapRoutes)
{
    app.MapPost("/indexnow/submit", (HttpContext context, IConfiguration configuration, IHostEnvironment env, IHttpClientFactory httpClientFactory) =>
        HandleIndexNowSubmitAsync(context, configuration, env, httpClientFactory, sitemapRoutes));
}

static async Task<IResult> HandleIndexNowSubmitAsync(
    HttpContext context,
    IConfiguration configuration,
    IHostEnvironment env,
    IHttpClientFactory httpClientFactory,
    string[] sitemapRoutes)
{
    if (!env.IsProduction())
    {
        return Results.NotFound();
    }

    if (!TryGetIndexNowOptions(configuration, out var options))
    {
        return Results.NotFound();
    }

    if (!IsIndexNowAuthorized(context, options.SubmitToken))
    {
        return Results.NotFound();
    }

    var baseUrl = GetBaseUrl(context);
    var urlList = BuildSitemapUrls(baseUrl, sitemapRoutes);
    var payload = new
    {
        host = context.Request.Host.Host,
        key = options.Key,
        keyLocation = $"{baseUrl}/{options.Key}.txt",
        urlList
    };

    var httpClient = httpClientFactory.CreateClient();
    var response = await httpClient.PostAsJsonAsync(options.Endpoint, payload);

    return Results.Json(new
    {
        submitted = urlList.Length,
        status = (int)response.StatusCode
    });
}

static bool TryGetIndexNowOptions(IConfiguration configuration, out IndexNowOptions options)
{
    options = default!;
    if (!configuration.GetValue<bool>("IndexNow:Enabled"))
    {
        return false;
    }

    var key = configuration["IndexNow:Key"];
    var submitToken = configuration["IndexNow:SubmitToken"];
    var endpoint = configuration["IndexNow:Endpoint"];

    if (string.IsNullOrWhiteSpace(key) || string.IsNullOrWhiteSpace(submitToken) || string.IsNullOrWhiteSpace(endpoint))
    {
        return false;
    }

    options = new IndexNowOptions(key, submitToken, endpoint);
    return true;
}

static bool IsIndexNowAuthorized(HttpContext context, string submitToken)
{
    if (!context.Request.Headers.TryGetValue("X-IndexNow-Token", out var providedToken))
    {
        return false;
    }

    return string.Equals(providedToken.ToString(), submitToken, StringComparison.Ordinal);
}

static void MapSitemapEndpoint(WebApplication app, string[] sitemapRoutes)
{
    app.MapGet("/sitemap.xml", (HttpContext context) =>
        Results.Text(BuildSitemapXml(context, sitemapRoutes), "application/xml"));
}

static void MapTestSupportEndpoints(WebApplication app)
{
    var enableTestSupportEndpoints = app.Environment.IsDevelopment()
                                    || app.Configuration.GetValue("Kokenz:TestSupport:Enabled", false);
    if (!enableTestSupportEndpoints)
    {
        return;
    }

    app.MapGet("/__tests/confirm-email", async (UserManager<AppUser> userManager, string email) =>
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user is null)
            {
                return Results.NotFound();
            }

            if (user.EmailConfirmed)
            {
                return Results.Ok();
            }

            var token = await userManager.GenerateEmailConfirmationTokenAsync(user);
            var result = await userManager.ConfirmEmailAsync(user, token);
            return result.Succeeded
                ? Results.Ok()
                : Results.BadRequest(result.Errors.Select(error => error.Description));
        });

    app.MapGet("/__tests/password-reset-token", async (UserManager<AppUser> userManager, string email) =>
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user is null)
            {
                return Results.NotFound();
            }

            var token = await userManager.GeneratePasswordResetTokenAsync(user);
            var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
            return Results.Text(encodedToken, "text/plain");
        });

    app.MapGet("/__tests/change-email-token", async (
            UserManager<AppUser> userManager,
            string email,
            string newEmail) =>
        {
            if (string.IsNullOrWhiteSpace(newEmail))
            {
                return Results.BadRequest("New email is required.");
            }

            var user = await userManager.FindByEmailAsync(email);
            if (user is null)
            {
                return Results.NotFound();
            }

            var token = await userManager.GenerateChangeEmailTokenAsync(user, newEmail);
            var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
            var userId = await userManager.GetUserIdAsync(user);

            return Results.Json(new { userId, code = encodedToken });
        });

    app.MapGet("/__tests/parent-pin-reset-token", async (UserManager<AppUser> userManager, string email) =>
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user is null)
            {
                return Results.NotFound();
            }

            var token = await userManager.GenerateUserTokenAsync(
                user,
                TokenOptions.DefaultProvider,
                AuthTokenPurposes.ParentPinReset);

            return Results.Text(token, "text/plain");
        });

    app.MapGet("/__tests/external-login", async (
            HttpContext context,
            string provider,
            string? email,
            string? returnUrl,
            string? providerKey,
            bool? includeEmail,
            string? plan,
            string? interval,
            string? priceId) =>
    {
        if (string.IsNullOrWhiteSpace(provider))
        {
            return Results.BadRequest("Provider is required.");
        }

            var key = providerKey ?? email ?? Guid.NewGuid().ToString("N");
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, key)
            };

            var includeEmailClaim = includeEmail ?? true;
            if (includeEmailClaim && !string.IsNullOrWhiteSpace(email))
            {
                claims.Add(new Claim(ClaimTypes.Email, email));
                claims.Add(new Claim(ClaimTypes.Name, email));
            }

            var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, provider));
            var properties = new AuthenticationProperties();
            properties.Items["LoginProvider"] = provider;

        var targetReturnUrl = string.IsNullOrWhiteSpace(returnUrl) ? "/Account/Manage" : returnUrl;
        var redirectQuery = new Dictionary<string, string?>
        {
            ["ReturnUrl"] = targetReturnUrl,
            ["Action"] = "LoginCallback"
        };

        if (!string.IsNullOrWhiteSpace(plan))
        {
            redirectQuery["plan"] = plan;
        }

        if (!string.IsNullOrWhiteSpace(interval))
        {
            redirectQuery["interval"] = interval;
        }

        if (!string.IsNullOrWhiteSpace(priceId))
        {
            redirectQuery["priceId"] = priceId;
        }

        var redirectUrl = QueryHelpers.AddQueryString("/Account/ExternalLogin", redirectQuery);
            properties.RedirectUri = redirectUrl;

            await context.SignInAsync(IdentityConstants.ExternalScheme, principal, properties);
            return Results.Redirect(redirectUrl);
        });

    app.MapGet("/__tests/link-external-login", async (
            HttpContext context,
            UserManager<AppUser> userManager,
            string provider,
            string? email,
            string? providerKey,
            bool? includeEmail) =>
        {
            if (string.IsNullOrWhiteSpace(provider))
            {
                return Results.BadRequest("Provider is required.");
            }

            if (context.User.Identity?.IsAuthenticated != true)
            {
                return Results.Unauthorized();
            }

            var userId = userManager.GetUserId(context.User);
            if (string.IsNullOrWhiteSpace(userId))
            {
                return Results.Unauthorized();
            }

            var key = providerKey ?? email ?? Guid.NewGuid().ToString("N");
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, key)
            };

            var includeEmailClaim = includeEmail ?? true;
            if (includeEmailClaim && !string.IsNullOrWhiteSpace(email))
            {
                claims.Add(new Claim(ClaimTypes.Email, email));
                claims.Add(new Claim(ClaimTypes.Name, email));
            }

            var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, provider));
            var properties = new AuthenticationProperties();
            properties.Items["LoginProvider"] = provider;
            const string externalXsrfKey = "XsrfId";
            properties.Items[externalXsrfKey] = userId;

            var redirectUrl = QueryHelpers.AddQueryString(
                "/Account/Manage/ExternalLogins",
                new Dictionary<string, string?>
                {
                    ["Action"] = "LinkLoginCallback"
                });
            properties.RedirectUri = redirectUrl;

            await context.SignInAsync(IdentityConstants.ExternalScheme, principal, properties);
            return Results.Redirect(redirectUrl);
        });
}

static string BuildSitemapXml(HttpContext context, string[] sitemapRoutes)
{
    var baseUrl = GetBaseUrl(context);
    var stringBuilder = new StringBuilder();
    stringBuilder.AppendLine("<?xml version=\"1.0\" encoding=\"utf-8\"?>");
    stringBuilder.AppendLine("<urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\">");

    foreach (var route in sitemapRoutes)
    {
        stringBuilder.AppendLine("  <url>");
        stringBuilder.AppendLine($"    <loc>{baseUrl}{route}</loc>");
        stringBuilder.AppendLine("  </url>");
    }

    stringBuilder.AppendLine("</urlset>");
    return stringBuilder.ToString();
}

static string GetBaseUrl(HttpContext context) => $"{context.Request.Scheme}://{context.Request.Host}";

static string[] BuildSitemapUrls(string baseUrl, string[] routes)
    => routes.Select(route => $"{baseUrl}{route}").ToArray();
