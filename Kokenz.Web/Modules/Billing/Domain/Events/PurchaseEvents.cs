using Kokenz.Web.Platform.Core.Domain.Common;
using Kokenz.Web.Modules.Billing.Domain.Model;

namespace Kokenz.Web.Modules.Billing.Domain.Events;

/// <summary>
/// Domain event raised when a one-time purchase is recorded as completed.
/// </summary>
public sealed record PurchaseCompleted(
    Guid PurchaseId,
    Guid UserId,
    Guid PlanId,
    PaymentProvider Provider,
    string ProviderPurchaseId,
    DateTimeOffset PurchasedOn) : Event;

/// <summary>
/// Domain event raised when a previously completed purchase is revoked.
/// </summary>
public sealed record PurchaseRevoked(Guid PurchaseId, DateTimeOffset RevokedOn) : Event;
