using Kokenz.Web.Platform.Core.Domain.Common;
using Kokenz.Web.Modules.Billing.Domain.Model;

namespace Kokenz.Web.Modules.Billing.Domain.Events;

/// <summary>
/// Domain event raised when an entitlement enters a trial state.
/// </summary>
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

/// <summary>
/// Domain event raised when an entitlement becomes active.
/// </summary>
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

/// <summary>
/// Domain event raised when an entitlement expires.
/// </summary>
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

/// <summary>
/// Domain event raised when an entitlement is revoked.
/// </summary>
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

/// <summary>
/// Domain event raised when an entitlement expiration date changes without changing the status.
/// </summary>
public sealed record EntitlementExpirationChanged(
    Guid EntitlementId,
    Guid UserId,
    Guid PlanId,
    EntitlementStatus Status,
    DateTimeOffset? ExpiresOn) : Event;
