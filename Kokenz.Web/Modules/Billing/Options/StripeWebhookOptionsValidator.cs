using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Kokenz.Web.Modules.Billing.Options;

public sealed class StripeWebhookOptionsValidator(IHostEnvironment environment) : IValidateOptions<StripeWebhookOptions>
{
    public ValidateOptionsResult Validate(string? name, StripeWebhookOptions options)
    {
        if (options is null)
        {
            return ValidateOptionsResult.Fail("Stripe webhook options are missing.");
        }

        if (IsLocalEnvironment(environment))
        {
            return ValidateOptionsResult.Success;
        }

        if (string.IsNullOrWhiteSpace(options.WebhookSecret))
        {
            return ValidateOptionsResult.Fail("Billing:Stripe:WebhookSecret must be configured outside Development/Testing.");
        }

        return ValidateOptionsResult.Success;
    }

    private static bool IsLocalEnvironment(IHostEnvironment hostEnvironment) =>
        hostEnvironment.IsDevelopment() || hostEnvironment.IsEnvironment("Testing");
}
