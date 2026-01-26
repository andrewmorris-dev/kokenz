using Kokenz.Web.Modules.Billing.Domain.Events;
using Kokenz.Web.Platform.Core.Domain.Common;

namespace Kokenz.Web.Modules.Billing.Domain.Model;

public sealed class Entitlement : EntityWithAudit<Guid>
{
    public Guid UserId { get; private set; }
    public Guid PlanId { get; private set; }
    public EntitlementStatus Status { get; private set; }
    public PaymentProvider SourceProvider { get; private set; }
    public string? SourceId { get; private set; }
    public DateTimeOffset EffectiveOn { get; private set; }
    public DateTimeOffset? ExpiresOn { get; private set; }
    public bool IsLifetime { get; private set; }

    public static Entitlement Create(
        Guid userId,
        Guid planId,
        EntitlementStatus status,
        PaymentProvider sourceProvider,
        string? sourceId,
        DateTimeOffset effectiveOn,
        DateTimeOffset? expiresOn,
        bool isLifetime)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("User id is required.", nameof(userId));
        }

        if (planId == Guid.Empty)
        {
            throw new ArgumentException("Plan id is required.", nameof(planId));
        }

        if (effectiveOn == default)
        {
            throw new ArgumentException("EffectiveOn must be a valid timestamp.", nameof(effectiveOn));
        }

        if (expiresOn.HasValue && expiresOn <= effectiveOn)
        {
            throw new ArgumentException("ExpiresOn must be later than EffectiveOn.", nameof(expiresOn));
        }

        if (isLifetime && expiresOn.HasValue)
        {
            throw new ArgumentException("Lifetime entitlements cannot have an expiration date.", nameof(expiresOn));
        }

        if (!string.IsNullOrWhiteSpace(sourceId) && sourceId.Length > Rules.SourceIdMaxLength)
        {
            throw new ArgumentException($"Source id cannot exceed {Rules.SourceIdMaxLength} characters.", nameof(sourceId));
        }

        var entitlement = new Entitlement
        {
            Id = Guid.CreateVersion7(),
            UserId = userId,
            PlanId = planId,
            Status = status,
            SourceProvider = sourceProvider,
            SourceId = sourceId?.Trim(),
            EffectiveOn = effectiveOn,
            ExpiresOn = expiresOn,
            IsLifetime = isLifetime
        };

        entitlement.AddStatusEvent(entitlement.Status);

        return entitlement;
    }

    public void UpdateStatus(EntitlementStatus status, DateTimeOffset? expiresOn)
    {
        if (expiresOn.HasValue && expiresOn <= EffectiveOn)
        {
            throw new ArgumentException("ExpiresOn must be later than EffectiveOn.", nameof(expiresOn));
        }

        if (IsLifetime && expiresOn.HasValue)
        {
            throw new ArgumentException("Lifetime entitlements cannot have an expiration date.", nameof(expiresOn));
        }

        var statusChanged = Status != status;
        var expirationChanged = ExpiresOn != expiresOn;

        Status = status;
        ExpiresOn = expiresOn;

        if (statusChanged)
        {
            AddStatusEvent(Status);
            return;
        }

        if (expirationChanged)
        {
            AddEvent(new EntitlementExpirationChanged(Id, UserId, PlanId, Status, ExpiresOn));
        }
    }

    private void AddStatusEvent(EntitlementStatus status)
    {
        switch (status)
        {
            case EntitlementStatus.Trial:
                AddEvent(new EntitlementTrialStarted(
                    Id,
                    UserId,
                    PlanId,
                    Status,
                    SourceProvider,
                    SourceId,
                    EffectiveOn,
                    ExpiresOn,
                    IsLifetime));
                break;
            case EntitlementStatus.Active:
                AddEvent(new EntitlementActivated(
                    Id,
                    UserId,
                    PlanId,
                    Status,
                    SourceProvider,
                    SourceId,
                    EffectiveOn,
                    ExpiresOn,
                    IsLifetime));
                break;
            case EntitlementStatus.Expired:
                AddEvent(new EntitlementExpired(
                    Id,
                    UserId,
                    PlanId,
                    Status,
                    SourceProvider,
                    SourceId,
                    EffectiveOn,
                    ExpiresOn,
                    IsLifetime));
                break;
            case EntitlementStatus.Revoked:
                AddEvent(new EntitlementRevoked(
                    Id,
                    UserId,
                    PlanId,
                    Status,
                    SourceProvider,
                    SourceId,
                    EffectiveOn,
                    ExpiresOn,
                    IsLifetime));
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(status), status, "Unknown entitlement status.");
        }
    }

    public static class Rules
    {
        public const int SourceIdMaxLength = 128;
    }
}
