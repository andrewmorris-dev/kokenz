using Kokenz.Web.Platform.Core.Module;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Kokenz.Web.Modules.Billing.Options;

/// <summary>
/// Validates that required Stripe webhook options are configured for the current environment.
/// </summary>
public sealed class StripeWebhookOptionsValidator(IHostEnvironment environment) : IValidateOptions<StripeWebhookOptions>
{
    /// <summary>
    /// Validates the options and returns a success/failure result.
    /// </summary>
    public ValidateOptionsResult Validate(string? name, StripeWebhookOptions options)
    {
        if (options is null)
        {
            return ValidateOptionsResult.Fail("Stripe webhook options are missing.");
        }

        if (environment.IsLocalLikeEnvironment())
        {
            return ValidateOptionsResult.Success;
        }

        if (string.IsNullOrWhiteSpace(options.WebhookSecret))
        {
            return ValidateOptionsResult.Fail("Billing:Stripe:WebhookSecret must be configured outside local-like environments.");
        }

        return ValidateOptionsResult.Success;
    }
}
