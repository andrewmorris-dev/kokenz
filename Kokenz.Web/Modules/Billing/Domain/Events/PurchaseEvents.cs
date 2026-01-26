using Kokenz.Web.Platform.Core.Domain.Common;
using Kokenz.Web.Modules.Billing.Domain.Model;

namespace Kokenz.Web.Modules.Billing.Domain.Events;

public sealed record PurchaseCompleted(
    Guid PurchaseId,
    Guid UserId,
    Guid PlanId,
    PaymentProvider Provider,
    string ProviderPurchaseId,
    DateTimeOffset PurchasedOn) : Event;

public sealed record PurchaseRevoked(Guid PurchaseId, DateTimeOffset RevokedOn) : Event;
