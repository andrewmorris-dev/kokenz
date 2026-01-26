using Kokenz.Web.Modules.Billing.Options;
using Kokenz.Web.Modules.Billing.Health;
using Kokenz.Web.Modules.Billing.Services.Providers;
using Kokenz.Web.Modules.Billing.Services.Providers.Stripe;
using Kokenz.Web.Platform.Core.Data.Seeder;
using Kokenz.Web.Platform.Core.Health;
using Kokenz.Web.Platform.Core.Module;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace Kokenz.Web.Modules.Billing;

public sealed class Module : IModule
{
    public WebApplicationBuilder Build(WebApplicationBuilder builder)
    {
        builder.Services.AddSeeder<Data.Seeder>(RunMode.RunAlways);

        builder.Services.AddOptions<StripeWebhookOptions>()
            .Bind(builder.Configuration.GetSection(StripeWebhookOptions.SectionName))
            .ValidateOnStart();

        builder.Services.AddSingleton<IValidateOptions<StripeWebhookOptions>, StripeWebhookOptionsValidator>();
        
        builder.Services.AddOptions<StripeHealthOptions>()
            .Bind(builder.Configuration.GetSection(StripeHealthOptions.SectionName));

        builder.Services.AddSingleton<StripeSignatureVerifier>();
        builder.Services.AddSingleton<StripeCatalogService>();
        if (builder.Configuration.GetValue<bool>("Billing:Stripe:UseTestStub"))
        {
            builder.Services.AddSingleton<IStripeCheckoutClient, TestStripeCheckoutClient>();
        }
        else
        {
            builder.Services.AddSingleton<IStripeCheckoutClient, StripeCheckoutClient>();
        }
        builder.Services.AddScoped<IPaymentProviderWebhookHandler, StripeWebhookHandler>();
        builder.Services.AddHealthChecks()
            .AddCheck<StripeHealthCheck>(
                "stripe",
                tags: new[] { HealthTags.Ready, HealthTags.External });

        return builder;
    }

    public WebApplication Configure(WebApplication app)
    {
        return app;
    }
}
