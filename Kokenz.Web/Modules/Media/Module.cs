using Kokenz.Web.Modules.Media.Options;
using Kokenz.Web.Modules.Media.Services;
using Kokenz.Web.Platform.Core.Module;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Azure.Storage.Blobs;

namespace Kokenz.Web.Modules.Media;

public class Module : IModule
{
    public WebApplicationBuilder Build(WebApplicationBuilder builder)
    {
        builder.AddAzureBlobContainerClient(
            MediaOptions.ContainerResourceName,
            settings => settings.BlobContainerName = MediaOptions.ContainerResourceName);

        builder.Services.TryAddSingleton(sp =>
        {
            var configuration = sp.GetRequiredService<IConfiguration>();
            var connectionString = configuration.GetConnectionString(MediaOptions.ContainerResourceName);
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    $"Connection string '{MediaOptions.ContainerResourceName}' is not configured. Ensure the AppHost references the storage resource or set ConnectionStrings:{MediaOptions.ContainerResourceName}.");
            }

            return new BlobContainerClient(connectionString, MediaOptions.ContainerResourceName);
        });

        builder.Services.AddScoped<IMediaStorage, AzureBlobMediaStorage>();

        builder.Services.AddOptions<MediaOptions>()
            .Bind(builder.Configuration.GetSection(MediaOptions.SectionName))
            .Validate(options => options.MaxUploadBytes > 0, "Media max upload bytes must be greater than 0.");

        builder.Services.AddOptions<MediaCleanupOptions>()
            .Bind(builder.Configuration.GetSection(MediaCleanupOptions.SectionName))
            .Validate(options => options.UnattachedRetentionDays > 0, "Media cleanup retention must be greater than 0 days.")
            .Validate(options => options.BatchSize > 0, "Media cleanup batch size must be greater than 0.")
            .Validate(options => options.MaxBatchesPerRun > 0, "Media cleanup max batches per run must be greater than 0.")
            .Validate(options => options.RunAtHourLocal is >= 0 and <= 23, "Media cleanup hour must be between 0 and 23.")
            .Validate(options => options.RunAtMinuteLocal is >= 0 and <= 59, "Media cleanup minute must be between 0 and 59.");

        builder.Services.AddScoped<MediaCleanupProcessor>();
        builder.Services.AddHostedService<MediaCleanupWorker>();

        return builder;
    }

    public WebApplication Configure(WebApplication app)
    {
        return app;
    }
}
