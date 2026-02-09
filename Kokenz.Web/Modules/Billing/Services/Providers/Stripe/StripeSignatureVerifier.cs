using System.Security.Cryptography;
using System.Text;
using Kokenz.Web.Modules.Billing.Options;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Kokenz.Web.Modules.Billing.Services.Providers.Stripe;

/// <summary>
/// Result of validating a Stripe webhook signature.
/// </summary>
/// <param name="IsValid">Whether the signature is valid.</param>
/// <param name="Error">Optional validation error when <paramref name="IsValid"/> is <c>false</c>.</param>
/// <param name="Timestamp">The parsed signature timestamp when available (UTC).</param>
public sealed record StripeSignatureValidationResult(bool IsValid, string? Error, DateTimeOffset? Timestamp);

/// <summary>
/// Verifies Stripe webhook signatures using the configured webhook secret.
/// </summary>
/// <remarks>
/// In Development/Testing, signature verification is treated as optional when no webhook secret is configured, to
/// support local iteration. Outside local environments, a missing secret causes validation to fail.
/// </remarks>
public sealed class StripeSignatureVerifier
{
    private readonly StripeWebhookOptions _options;
    private readonly IHostEnvironment _environment;
    private readonly ILogger<StripeSignatureVerifier> _logger;
    private bool _missingSecretLogged;

    public StripeSignatureVerifier(
        IOptions<StripeWebhookOptions> options,
        IHostEnvironment environment,
        ILogger<StripeSignatureVerifier> logger)
    {
        _options = options.Value ?? new StripeWebhookOptions();
        _environment = environment;
        _logger = logger;
    }

    /// <summary>
    /// Validates the Stripe signature header for the given payload.
    /// </summary>
    /// <param name="payload">The raw request body.</param>
    /// <param name="signatureHeader">The <c>Stripe-Signature</c> header value.</param>
    /// <returns>A validation result indicating whether the signature is valid.</returns>
    public StripeSignatureValidationResult Validate(string payload, string signatureHeader)
    {
        if (string.IsNullOrWhiteSpace(_options.WebhookSecret))
        {
            if (IsLocalEnvironment())
            {
                LogMissingSecretOnce();
                return new StripeSignatureValidationResult(true, null, null);
            }

            return new StripeSignatureValidationResult(false, "Stripe webhook secret is not configured.", null);
        }

        if (string.IsNullOrWhiteSpace(signatureHeader))
        {
            return new StripeSignatureValidationResult(false, "Stripe signature header is missing.", null);
        }

        if (!TryParseHeader(signatureHeader, out var timestamp, out var signatures))
        {
            return new StripeSignatureValidationResult(false, "Stripe signature header is malformed.", null);
        }

        var tolerance = _options.ToleranceSeconds;
        if (tolerance > 0)
        {
            var now = DateTimeOffset.UtcNow;
            var signatureTime = DateTimeOffset.FromUnixTimeSeconds(timestamp);
            if (Math.Abs((now - signatureTime).TotalSeconds) > tolerance)
            {
                return new StripeSignatureValidationResult(false, "Stripe signature timestamp is outside tolerance.", signatureTime);
            }
        }

        var computed = ComputeSignature(_options.WebhookSecret, timestamp, payload);
        foreach (var signature in signatures)
        {
            if (SecureEquals(signature, computed))
            {
                return new StripeSignatureValidationResult(true, null, DateTimeOffset.FromUnixTimeSeconds(timestamp));
            }
        }

        return new StripeSignatureValidationResult(false, "Stripe signature does not match.", DateTimeOffset.FromUnixTimeSeconds(timestamp));
    }

    private static string ComputeSignature(string secret, long timestamp, string payload)
    {
        var signedPayload = $"{timestamp}.{payload}";
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(signedPayload));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static bool SecureEquals(string left, string right)
    {
        var leftBytes = Encoding.UTF8.GetBytes(left);
        var rightBytes = Encoding.UTF8.GetBytes(right);

        return leftBytes.Length == rightBytes.Length &&
               CryptographicOperations.FixedTimeEquals(leftBytes, rightBytes);
    }

    private static bool TryParseHeader(string header, out long timestamp, out List<string> signatures)
    {
        timestamp = 0;
        signatures = [];

        var parts = header.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var part in parts)
        {
            var kvp = part.Split('=', 2, StringSplitOptions.TrimEntries);
            if (kvp.Length != 2)
            {
                continue;
            }

            var key = kvp[0];
            var value = kvp[1];

            if (key.Equals("t", StringComparison.OrdinalIgnoreCase))
            {
                if (long.TryParse(value, out var parsed))
                {
                    timestamp = parsed;
                }
            }
            else if (key.Equals("v1", StringComparison.OrdinalIgnoreCase))
            {
                if (!string.IsNullOrWhiteSpace(value))
                {
                    signatures.Add(value);
                }
            }
        }

        return timestamp > 0 && signatures.Count > 0;
    }

    private bool IsLocalEnvironment() =>
        _environment.IsDevelopment() || _environment.IsEnvironment("Testing");

    private void LogMissingSecretOnce()
    {
        if (_missingSecretLogged)
        {
            return;
        }

        _missingSecretLogged = true;
        _logger.LogWarning(
            "Stripe webhook signature verification is disabled because the webhook secret is missing in {Environment}.",
            _environment.EnvironmentName);
    }
}
