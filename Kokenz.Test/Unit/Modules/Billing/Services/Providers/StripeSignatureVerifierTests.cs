using System.Security.Cryptography;
using System.Text;
using Kokenz.Web.Modules.Billing.Services.Providers.Stripe;
using Kokenz.Web.Modules.Billing.Options;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Kokenz.Test.Unit.Modules.Billing.Services.Providers;

public static class StripeSignatureVerifierTests
{
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class ValidateShould
    {
        [Fact]
        public void AcceptValidSignature()
        {
            const string secret = "whsec_test";
            const string payload = "{\"id\":\"evt_test\"}";
            var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var signature = BuildSignatureHeader(secret, timestamp, payload);

            var verifier = CreateVerifier(new StripeWebhookOptions
            {
                WebhookSecret = secret,
                ToleranceSeconds = 0
            }, Environments.Production);

            var result = verifier.Validate(payload, signature);

            result.IsValid.ShouldBeTrue();
            result.Error.ShouldBeNull();
        }

        [Fact]
        public void RejectInvalidSignature()
        {
            const string secret = "whsec_test";
            const string payload = "{\"id\":\"evt_test\"}";
            var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var signature = $"t={timestamp},v1=invalid";

            var verifier = CreateVerifier(new StripeWebhookOptions
            {
                WebhookSecret = secret,
                ToleranceSeconds = 0
            }, Environments.Production);

            var result = verifier.Validate(payload, signature);

            result.IsValid.ShouldBeFalse();
        }

        [Fact]
        public void RejectWhenSecretMissingInProduction()
        {
            var verifier = CreateVerifier(new StripeWebhookOptions
            {
                WebhookSecret = string.Empty,
                ToleranceSeconds = 0
            }, Environments.Production);

            var result = verifier.Validate("{}", "t=1,v1=abc");

            result.IsValid.ShouldBeFalse();
            result.Error.ShouldNotBeNull();
        }

        [Fact]
        public void AllowWhenSecretMissingInDevelopment()
        {
            var verifier = CreateVerifier(new StripeWebhookOptions
            {
                WebhookSecret = string.Empty,
                ToleranceSeconds = 0
            }, Environments.Development);

            var result = verifier.Validate("{}", string.Empty);

            result.IsValid.ShouldBeTrue();
            result.Error.ShouldBeNull();
        }
    }

    private static StripeSignatureVerifier CreateVerifier(StripeWebhookOptions options, string environmentName) =>
        new(Options.Create(options), new TestHostEnvironment(environmentName), NullLogger<StripeSignatureVerifier>.Instance);

    private static string BuildSignatureHeader(string secret, long timestamp, string payload)
    {
        var signedPayload = $"{timestamp}.{payload}";
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(signedPayload));
        var signature = Convert.ToHexString(hash).ToLowerInvariant();
        return $"t={timestamp},v1={signature}";
    }

    private sealed class TestHostEnvironment(string environmentName) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = environmentName;
        public string ApplicationName { get; set; } = "Kokenz.Test";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
