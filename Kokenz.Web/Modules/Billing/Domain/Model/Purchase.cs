using Kokenz.Web.Modules.Billing.Domain.Events;
using Kokenz.Web.Platform.Core.Domain.Common;

namespace Kokenz.Web.Modules.Billing.Domain.Model;

/// <summary>
/// Represents a completed one-time purchase for a user and plan.
/// </summary>
/// <remarks>
/// Purchases are sourced from a payment provider and can later be revoked (for example due to refunds).
/// </remarks>
public sealed class Purchase : EntityWithAudit<Guid>
{
    public Guid UserId { get; private set; }
    public Guid PlanId { get; private set; }
    public PaymentProvider Provider { get; private set; }
    public string ProviderPurchaseId { get; private set; } = string.Empty;
    public DateTimeOffset PurchasedOn { get; private set; }
    public DateTimeOffset? RevokedOn { get; private set; }

    /// <summary>
    /// Creates a new purchase and emits a <see cref="PurchaseCompleted"/> domain event.
    /// </summary>
    public static Purchase Create(
        Guid userId,
        Guid planId,
        PaymentProvider provider,
        string providerPurchaseId,
        DateTimeOffset purchasedOn)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("User id is required.", nameof(userId));
        }

        if (planId == Guid.Empty)
        {
            throw new ArgumentException("Plan id is required.", nameof(planId));
        }

        if (provider == PaymentProvider.None)
        {
            throw new ArgumentException("Provider is required.", nameof(provider));
        }

        if (string.IsNullOrWhiteSpace(providerPurchaseId))
        {
            throw new ArgumentException("Provider purchase id is required.", nameof(providerPurchaseId));
        }

        if (providerPurchaseId.Length > Rules.ProviderIdMaxLength)
        {
            throw new ArgumentException($"Provider purchase id cannot exceed {Rules.ProviderIdMaxLength} characters.", nameof(providerPurchaseId));
        }

        var purchase = new Purchase
        {
            Id = Guid.CreateVersion7(),
            UserId = userId,
            PlanId = planId,
            Provider = provider,
            ProviderPurchaseId = providerPurchaseId.Trim(),
            PurchasedOn = purchasedOn
        };

        purchase.AddEvent(new PurchaseCompleted(
            purchase.Id,
            purchase.UserId,
            purchase.PlanId,
            purchase.Provider,
            purchase.ProviderPurchaseId,
            purchase.PurchasedOn));

        return purchase;
    }

    /// <summary>
    /// Marks the purchase as revoked and emits a <see cref="PurchaseRevoked"/> domain event.
    /// </summary>
    public void Revoke(DateTimeOffset revokedOn)
    {
        if (revokedOn == default)
        {
            throw new ArgumentException("RevokedOn must be a valid timestamp.", nameof(revokedOn));
        }

        RevokedOn = revokedOn;

        AddEvent(new PurchaseRevoked(Id, RevokedOn.Value));
    }

    /// <summary>
    /// Validation limits for purchase fields.
    /// </summary>
    public static class Rules
    {
        public const int ProviderIdMaxLength = 128;
    }
}
