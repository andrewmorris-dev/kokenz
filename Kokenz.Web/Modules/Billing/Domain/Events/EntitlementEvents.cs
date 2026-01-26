using Kokenz.Web.Platform.Core.Domain.Common;
using Kokenz.Web.Modules.Billing.Domain.Model;

namespace Kokenz.Web.Modules.Billing.Domain.Events;

public sealed record EntitlementTrialStarted(
    Guid EntitlementId,
    Guid UserId,
    Guid PlanId,
    EntitlementStatus Status,
    PaymentProvider SourceProvider,
    string? SourceId,
    DateTimeOffset EffectiveOn,
    DateTimeOffset? ExpiresOn,
    bool IsLifetime) : Event;

public sealed record EntitlementActivated(
    Guid EntitlementId,
    Guid UserId,
    Guid PlanId,
    EntitlementStatus Status,
    PaymentProvider SourceProvider,
    string? SourceId,
    DateTimeOffset EffectiveOn,
    DateTimeOffset? ExpiresOn,
    bool IsLifetime) : Event;

public sealed record EntitlementExpired(
    Guid EntitlementId,
    Guid UserId,
    Guid PlanId,
    EntitlementStatus Status,
    PaymentProvider SourceProvider,
    string? SourceId,
    DateTimeOffset EffectiveOn,
    DateTimeOffset? ExpiresOn,
    bool IsLifetime) : Event;

public sealed record EntitlementRevoked(
    Guid EntitlementId,
    Guid UserId,
    Guid PlanId,
    EntitlementStatus Status,
    PaymentProvider SourceProvider,
    string? SourceId,
    DateTimeOffset EffectiveOn,
    DateTimeOffset? ExpiresOn,
    bool IsLifetime) : Event;

public sealed record EntitlementExpirationChanged(
    Guid EntitlementId,
    Guid UserId,
    Guid PlanId,
    EntitlementStatus Status,
    DateTimeOffset? ExpiresOn) : Event;
