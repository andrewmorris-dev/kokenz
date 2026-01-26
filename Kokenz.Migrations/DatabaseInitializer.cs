using Duende.IdentityServer.EntityFramework.DbContexts;
using Kokenz.Web.Modules.Gateway.Data;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Migrations;

internal static class DatabaseInitializer
{
    public static async Task EnsureReadyAsync(IServiceProvider serviceProvider, ILogger logger, CancellationToken stoppingToken)
    {
        using var scope = serviceProvider.CreateScope();
        await using var appDb = scope.ServiceProvider.GetRequiredService<AppDb>();
        var contexts = new List<(DbContext Context, string Name)>
        {
            (appDb, nameof(AppDb))
        };

        var persistedGrantDb = scope.ServiceProvider.GetService<PersistedGrantDbContext>();
        if (persistedGrantDb is not null)
        {
            contexts.Add((persistedGrantDb, nameof(PersistedGrantDbContext)));
        }

        var contextNames = string.Join(", ", contexts.Select(context => context.Name));
        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation("Ensuring database availability for {Context}...", contextNames);
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (await appDb.Database.CanConnectAsync(stoppingToken))
                {
                    foreach (var (context, name) in contexts)
                    {
                        await ApplySchemaAsync(context, name, logger, stoppingToken);
                    }
                    return;
                }
            }
            catch (Exception ex)
            {
                if (logger.IsEnabled(LogLevel.Debug))
                {
                    logger.LogDebug(ex, "Database connectivity probe failed for {Context}.", contextNames);
                }
            }

            await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
        }
    }

    private static async Task ApplySchemaAsync(DbContext db, string contextName, ILogger logger, CancellationToken stoppingToken)
    {
        var migrations = db.Database.GetMigrations();

        if (migrations.Any())
        {
            if (logger.IsEnabled(LogLevel.Information))
            {
                logger.LogInformation("Applying migrations for {Context}...", contextName);
            }

            await db.Database.MigrateAsync(stoppingToken);

            if (logger.IsEnabled(LogLevel.Information))
            {
                logger.LogInformation("Migrations applied for {Context}.", contextName);
            }

            return;
        }

        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation("No migrations found for {Context}. Ensuring database is created...", contextName);
        }

        await db.Database.EnsureCreatedAsync(stoppingToken);

        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation("Database created for {Context}.", contextName);
        }
    }
}
