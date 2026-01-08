using Kokenz.Migrations;
using Kokenz.Web.Platform.Core.Module;

var builder = WebApplication.CreateBuilder(args);

builder.AddKokenz();

var app = builder.Build();

if (app.Environment.IsProduction())
{
    app.Logger.LogWarning("Kokenz.Migrations seeding is disabled in production.");
    return;
}

await MigrationRunner.RunAsync(app.Services, app.Logger, CancellationToken.None);
