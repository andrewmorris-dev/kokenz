using Kokenz.Web.Platform.Core.Domain.Common;

namespace Kokenz.Web.Modules.Auth.Domain.Model;

/// <summary>
/// Tracks a signup flow from initial intent through checkout and completion.
/// </summary>
/// <remarks>
/// Signup intents capture marketing attribution (UTM parameters), client context (referrer/user agent), and the
/// selected plan/price information used during onboarding.
/// </remarks>
public sealed class SignupIntent : EntityWithAudit<Guid>
{
    public Guid? UserId { get; private set; }
    public string Email { get; private set; } = string.Empty;
    public string Provider { get; private set; } = string.Empty;
    public string? PlanKey { get; private set; }
    public string? PlanInterval { get; private set; }
    public Guid? PlanPriceId { get; private set; }
    public SignupIntentStatus Status { get; private set; } = SignupIntentStatus.Pending;
    public string? CheckoutSessionId { get; private set; }
    public string? CheckoutUrl { get; private set; }
    public string? UtmSource { get; private set; }
    public string? UtmMedium { get; private set; }
    public string? UtmCampaign { get; private set; }
    public string? UtmTerm { get; private set; }
    public string? UtmContent { get; private set; }
    public string? Referrer { get; private set; }
    public string? UserAgent { get; private set; }
    public string? IpAddress { get; private set; }

    /// <summary>
    /// Creates a new signup intent in the <see cref="SignupIntentStatus.Pending"/> state.
    /// </summary>
    public static SignupIntent Create(
        Guid? userId,
        string email,
        string provider,
        string? planKey,
        string? planInterval,
        Guid? planPriceId,
        string? utmSource,
        string? utmMedium,
        string? utmCampaign,
        string? utmTerm,
        string? utmContent,
        string? referrer,
        string? userAgent,
        string? ipAddress)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new ArgumentException("Email is required.", nameof(email));
        }

        if (string.IsNullOrWhiteSpace(provider))
        {
            throw new ArgumentException("Provider is required.", nameof(provider));
        }

        var normalizedEmail = NormalizeRequired(email, Rules.EmailMaxLength);
        var normalizedProvider = NormalizeRequired(provider, Rules.ProviderMaxLength);

        return new SignupIntent
        {
            Id = Guid.CreateVersion7(),
            UserId = userId,
            Email = normalizedEmail,
            Provider = normalizedProvider,
            PlanKey = NormalizeOptional(planKey, Rules.PlanKeyMaxLength),
            PlanInterval = NormalizeOptional(planInterval, Rules.PlanIntervalMaxLength),
            PlanPriceId = planPriceId,
            Status = SignupIntentStatus.Pending,
            UtmSource = NormalizeOptional(utmSource, Rules.UtmMaxLength),
            UtmMedium = NormalizeOptional(utmMedium, Rules.UtmMaxLength),
            UtmCampaign = NormalizeOptional(utmCampaign, Rules.UtmMaxLength),
            UtmTerm = NormalizeOptional(utmTerm, Rules.UtmMaxLength),
            UtmContent = NormalizeOptional(utmContent, Rules.UtmMaxLength),
            Referrer = NormalizeOptional(referrer, Rules.ReferrerMaxLength),
            UserAgent = NormalizeOptional(userAgent, Rules.UserAgentMaxLength),
            IpAddress = NormalizeOptional(ipAddress, Rules.IpAddressMaxLength)
        };
    }

    /// <summary>
    /// Marks checkout as started and stores the provider checkout session id/url.
    /// </summary>
    public void MarkCheckoutStarted(string? checkoutSessionId, string? checkoutUrl)
    {
        Status = SignupIntentStatus.CheckoutStarted;
        CheckoutSessionId = NormalizeOptional(checkoutSessionId, Rules.CheckoutSessionIdMaxLength);
        CheckoutUrl = NormalizeOptional(checkoutUrl, Rules.CheckoutUrlMaxLength);
    }

    /// <summary>
    /// Marks the signup intent as completed.
    /// </summary>
    public void MarkCompleted()
    {
        Status = SignupIntentStatus.Completed;
    }

    /// <summary>
    /// Marks the signup intent as abandoned.
    /// </summary>
    public void MarkAbandoned()
    {
        Status = SignupIntentStatus.Abandoned;
    }

    private static string NormalizeRequired(string value, int maxLength)
    {
        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            return trimmed[..maxLength];
        }

        return trimmed;
    }

    private static string? NormalizeOptional(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            return trimmed[..maxLength];
        }

        return trimmed;
    }

    /// <summary>
    /// Validation limits for signup intent fields.
    /// </summary>
    public static class Rules
    {
        public const int EmailMaxLength = 320;
        public const int ProviderMaxLength = 60;
        public const int PlanKeyMaxLength = 60;
        public const int PlanIntervalMaxLength = 32;
        public const int CheckoutSessionIdMaxLength = 255;
        public const int CheckoutUrlMaxLength = 1024;
        public const int UtmMaxLength = 200;
        public const int ReferrerMaxLength = 1024;
        public const int UserAgentMaxLength = 512;
        public const int IpAddressMaxLength = 64;
    }
}
