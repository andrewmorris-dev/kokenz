using System.Text;
using Kokenz.Web.Components;
using Kokenz.Shared.Services;
using Kokenz.Web.Services;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    .AddInteractiveWebAssemblyComponents();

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

var sitemapRoutes = new[]
{
    "/",
    "/about",
    "/features",
    "/how-it-works",
    "/reviews",
    "/subscribe",
    "/download"
};

app.MapGet("/robots.txt", (HttpContext context, IHostEnvironment env) =>
{
    if (!env.IsProduction())
    {
        return Results.Text("User-agent: *\nDisallow: /", "text/plain");
    }

    var baseUrl = $"{context.Request.Scheme}://{context.Request.Host}";
    var robots = new StringBuilder()
        .AppendLine("User-agent: *")
        .AppendLine("Allow: /")
        .AppendLine($"Sitemap: {baseUrl}/sitemap.xml")
        .ToString();

    return Results.Text(robots, "text/plain");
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
