using Azure.Storage.Blobs;
using Kokenz.Web.Modules.Messaging.Options;
using Kokenz.Web.Modules.Messaging.Providers.Email;
using Kokenz.Web.Modules.Messaging.Services;
using Kokenz.Web.Modules.Messaging.Storage;
using Kokenz.Web.Platform.Core.Module;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Kokenz.Web.Modules.Messaging;

public class Module : IModule
{
    public WebApplicationBuilder Build(WebApplicationBuilder builder)
    {
        var isLocalEnvironment = builder.Environment.IsDevelopment()
            || builder.Environment.IsEnvironment("Testing")
            || builder.Environment.IsEnvironment("Preview");

        var configuredDeliveryEnabled = builder.Configuration.GetValue<bool?>("Messaging:Email:DeliveryEnabled");
        var deliveryEnabled = configuredDeliveryEnabled ?? !isLocalEnvironment;
        var useTestSender = !deliveryEnabled;

        builder.AddAzureBlobContainerClient(
            MessagingStorageDefaults.ContainerResourceName,
            settings => settings.BlobContainerName = MessagingStorageDefaults.ContainerName);

        builder.Services.TryAddSingleton(sp =>
        {
            var configuration = sp.GetRequiredService<IConfiguration>();
            var connectionString = configuration.GetConnectionString(MessagingStorageDefaults.ContainerResourceName);
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    $"Connection string '{MessagingStorageDefaults.ContainerResourceName}' is not configured. Ensure the AppHost references the storage resource or set ConnectionStrings:{MessagingStorageDefaults.ContainerResourceName}.");
            }

            return new BlobContainerClient(connectionString, MessagingStorageDefaults.ContainerName);
        });

        var optionsBuilder = builder.Services.AddOptions<MessagingOptions>()
            .Bind(builder.Configuration.GetSection(MessagingOptions.SectionName))
            .Validate(options => !string.IsNullOrWhiteSpace(options.Email.FromEmailAddress),
                "Messaging:Email:FromEmailAddress is required.");

        if (!useTestSender)
        {
            optionsBuilder.Validate(options => !string.IsNullOrWhiteSpace(options.Postmark.ServerToken),
                "Messaging:Postmark:ServerToken is required.");
        }

        optionsBuilder.ValidateOnStart();

        if (useTestSender)
        {
            builder.Services.AddSingleton<IEmailSender, TestEmailSender>();
        }
        else
        {
            builder.Services.AddSingleton<IEmailSender, PostmarkEmailSender>();
        }
        builder.Services.AddScoped<IMessageBodyStorage, AzureBlobMessageBodyStorage>();
        builder.Services.AddScoped<IEmailTemplateRenderer, RazorComponentEmailTemplateRenderer>();
        builder.Services.AddSingleton<IEmailLayoutService, EmailLayoutService>();
        builder.Services.AddScoped<IEmailComposer, EmailComposer>();
        builder.Services.AddScoped<EmailDispatchService>();

        return builder;
    }

    public WebApplication Configure(WebApplication app)
    {
        return app;
    }
}
