using System.Text;
using System.Net.Http.Json;
using Kokenz.Web.Components;
using Kokenz.Shared.Services;
using Kokenz.Web.Services;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    .AddInteractiveWebAssemblyComponents();
builder.Services.AddHttpClient();

// Add device-specific services used by the Kokenz.Shared project
builder.Services.AddSingleton<IFormFactor, FormFactor>();

var app = builder.Build();

app.MapDefaultEndpoints();

// Configure the HTTP request pipeline.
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

if (!app.Environment.IsProduction())
{
    app.Use(async (context, next) =>
    {
        context.Response.Headers.Append("X-Robots-Tag", "noindex, nofollow");
        await next();
    });
}

app.UseAntiforgery();

if (app.Configuration.GetValue<bool>("SeoLogging:LogAiCrawlerRequests"))
{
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
        if (context.Request.Headers.TryGetValue("User-Agent", out var userAgent))
        {
            var userAgentString = userAgent.ToString();
            if (aiCrawlerUserAgentMarkers.Any(marker => userAgentString.Contains(marker, StringComparison.OrdinalIgnoreCase)))
            {
                app.Logger.LogInformation(
                    "AI crawler request {UserAgent} {Method} {Path}",
                    userAgentString,
                    context.Request.Method,
                    context.Request.Path);
            }
        }

        await next();
    });
}

var sitemapRoutes = new[]
{
    "/",
    "/about",
    "/features",
    "/how-it-works",
    "/token-system",
    "/privacy-and-kid-safety",
    "/faq",
    "/reviews",
    "/subscribe",
    "/download"
};

app.MapGet("/robots.txt", (HttpContext context, IConfiguration configuration, IHostEnvironment env) =>
{
    if (!env.IsProduction())
    {
        return Results.Text("User-agent: *\nDisallow: /", "text/plain");
    }

    var baseUrl = $"{context.Request.Scheme}://{context.Request.Host}";
    var disallowAiTraining = configuration.GetValue<bool?>("Robots:DisallowAiTraining") ?? true;
    var builder = new StringBuilder()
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
        builder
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

    builder
        .AppendLine("")
        .AppendLine($"Sitemap: {baseUrl}/sitemap.xml");

    return Results.Text(builder.ToString(), "text/plain");
});

var configuredIndexNowKey = app.Configuration["IndexNow:Key"];
if (!string.IsNullOrWhiteSpace(configuredIndexNowKey))
{
    app.MapGet($"/{configuredIndexNowKey}.txt", () => Results.Text(configuredIndexNowKey, "text/plain"));
}

app.MapPost("/indexnow/submit", async (HttpContext context, IConfiguration configuration, IHostEnvironment env, IHttpClientFactory httpClientFactory) =>
{
    if (!env.IsProduction())
        return Results.NotFound();

    var enabled = configuration.GetValue<bool>("IndexNow:Enabled");
    var key = configuration["IndexNow:Key"];
    var submitToken = configuration["IndexNow:SubmitToken"];

    if (!enabled || string.IsNullOrWhiteSpace(key) || string.IsNullOrWhiteSpace(submitToken))
        return Results.NotFound();

    if (!context.Request.Headers.TryGetValue("X-IndexNow-Token", out var providedToken))
        return Results.NotFound();

    if (!string.Equals(providedToken.ToString(), submitToken, StringComparison.Ordinal))
        return Results.NotFound();

    var baseUrl = $"{context.Request.Scheme}://{context.Request.Host}";
    var payload = new
    {
        host = context.Request.Host.Host,
        key,
        keyLocation = $"{baseUrl}/{key}.txt",
        urlList = sitemapRoutes.Select(route => $"{baseUrl}{route}").ToArray()
    };

    var httpClient = httpClientFactory.CreateClient();
    var response = await httpClient.PostAsJsonAsync("https://api.indexnow.org/indexnow", payload);

    return Results.Json(new
    {
        submitted = payload.urlList.Length,
        status = (int)response.StatusCode
    });
});

app.MapGet("/sitemap.xml", (HttpContext context) =>
{
    var baseUrl = $"{context.Request.Scheme}://{context.Request.Host}";
    var builder = new StringBuilder();
    builder.AppendLine("<?xml version=\"1.0\" encoding=\"utf-8\"?>");
    builder.AppendLine("<urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\">");

    foreach (var route in sitemapRoutes)
    {
        builder.AppendLine("  <url>");
        builder.AppendLine($"    <loc>{baseUrl}{route}</loc>");
        builder.AppendLine("  </url>");
    }

    builder.AppendLine("</urlset>");
    return Results.Text(builder.ToString(), "application/xml");
});

app.MapStaticAssets();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(
        typeof(Kokenz.Shared._Imports).Assembly,
        typeof(Kokenz.Web.Client._Imports).Assembly);

await app.RunAsync();
