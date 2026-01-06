using System.Text;
using Kokenz.Shared.Services;
using Kokenz.Web.Components;
using Kokenz.Web.Options;
using Kokenz.Web.Services;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    .AddInteractiveWebAssemblyComponents();
builder.Services.AddHttpClient();

var kokenzConnectionString = builder.Configuration.GetConnectionString("kokenz");
if (string.IsNullOrWhiteSpace(kokenzConnectionString))
{
    throw new InvalidOperationException(
        "Connection string 'kokenz' is not configured. Ensure the AppHost references the database resource or set ConnectionStrings:kokenz.");
}

builder.Services.AddSingleton<NpgsqlDataSource>(_ =>
{
    var dataSourceBuilder = new NpgsqlDataSourceBuilder(kokenzConnectionString);
    return dataSourceBuilder.Build();
});

// Add device-specific services used by the Kokenz.Shared project
builder.Services.AddSingleton<IFormFactor, FormFactor>();

var app = builder.Build();

app.MapDefaultEndpoints();

// Configure the HTTP request pipeline.
ConfigureRequestPipeline(app);
ConfigureRobotsTagHeader(app);
app.UseAntiforgery();
ConfigureAiCrawlerLogging(app);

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

await app.RunAsync();

static void ConfigureRequestPipeline(WebApplication app)
{
    if (app.Environment.IsDevelopment())
    {
        app.UseWebAssemblyDebugging();
    }
    else
    {
        app.UseExceptionHandler("/Error", createScopeForErrors: true);
        // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
        app.UseHsts();
    }

    app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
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

    logger.LogInformation(
        "AI crawler request {UserAgent} {Method} {Path}",
        userAgentString,
        context.Request.Method,
        context.Request.Path);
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
