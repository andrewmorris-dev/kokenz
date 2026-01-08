using Kokenz.Web.Modules.Gateway.Data;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Migrations;

internal static class DatabaseInitializer
{
    public static async Task EnsureReadyAsync(IServiceProvider serviceProvider, ILogger logger, CancellationToken stoppingToken)
    {
        using var scope = serviceProvider.CreateScope();
        await using var db = scope.ServiceProvider.GetRequiredService<AppDb>();

        const string contextName = nameof(AppDb);

        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation("Ensuring database availability for {Context}...", contextName);
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (await db.Database.CanConnectAsync(stoppingToken))
                {
                    await ApplySchemaAsync(db, logger, stoppingToken);
                    return;
                }
            }
            catch (Exception ex)
            {
                if (logger.IsEnabled(LogLevel.Debug))
                {
                    logger.LogDebug(ex, "Database connectivity probe failed for {Context}.", contextName);
                }
            }

            await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
        }
    }

    private static async Task ApplySchemaAsync(AppDb db, ILogger logger, CancellationToken stoppingToken)
    {
        const string contextName = nameof(AppDb);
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
