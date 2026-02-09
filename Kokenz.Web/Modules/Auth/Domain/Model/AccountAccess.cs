using Kokenz.Web.Platform.Core.Domain.Common;
using Kokenz.Web.Shared.Auth.Signup;

namespace Kokenz.Web.Modules.Auth.Domain.Model;

/// <summary>
/// Represents the current access state for a user account (for example active vs suspended).
/// </summary>
/// <remarks>
/// Access status is influenced by billing/entitlement state and can be used by authentication/authorization policies
/// to gate sign-in or API access.
/// </remarks>
public sealed class AccountAccess : EntityWithAudit<Guid>
{
    public Guid UserId { get; private set; }
    public AccountAccessStatus Status { get; private set; }
    public string? Reason { get; private set; }
    public string? LastCheckoutSessionId { get; private set; }
    public DateTimeOffset? ActivatedOn { get; private set; }

    /// <summary>
    /// Creates a new access record for a user.
    /// </summary>
    public static AccountAccess Create(
        Guid userId,
        AccountAccessStatus status,
        string? reason,
        string? checkoutSessionId,
        DateTimeOffset now)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("User id is required.", nameof(userId));
        }

        var normalizedReason = NormalizeOptional(reason, Rules.ReasonMaxLength);
        var normalizedSessionId = NormalizeOptional(checkoutSessionId, Rules.CheckoutSessionIdMaxLength);

        return new AccountAccess
        {
            Id = Guid.CreateVersion7(),
            UserId = userId,
            Status = status,
            Reason = normalizedReason,
            LastCheckoutSessionId = normalizedSessionId,
            ActivatedOn = status == AccountAccessStatus.Active ? now : null
        };
    }

    /// <summary>
    /// Updates the access status and stores optional context (reason and last checkout session id).
    /// </summary>
    public void SetStatus(
        AccountAccessStatus status,
        string? reason,
        string? checkoutSessionId,
        DateTimeOffset now)
    {
        Status = status;
        Reason = NormalizeOptional(reason, Rules.ReasonMaxLength);
        LastCheckoutSessionId = NormalizeOptional(checkoutSessionId, Rules.CheckoutSessionIdMaxLength);

        if (status == AccountAccessStatus.Active && !ActivatedOn.HasValue)
        {
            ActivatedOn = now;
        }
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
    /// Validation limits for account access fields.
    /// </summary>
    public static class Rules
    {
        public const int ReasonMaxLength = 500;
        public const int CheckoutSessionIdMaxLength = 255;
    }
}
