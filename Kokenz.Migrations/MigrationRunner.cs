using Kokenz.Web.Platform.Core.Module;

namespace Kokenz.Migrations;

public static class MigrationRunner
{
    public static async Task RunAsync(IServiceProvider services, ILogger logger, CancellationToken cancellationToken)
    {
        await DatabaseInitializer.EnsureReadyAsync(services, logger, cancellationToken);
        await services.RunSeedersAsync(cancellationToken);

        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation("Kokenz.Migrations seeding completed.");
        }
    }
}
