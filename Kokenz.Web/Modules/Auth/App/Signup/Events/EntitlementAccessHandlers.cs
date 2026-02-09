using Kokenz.Web.Modules.Auth.Data;
using Kokenz.Web.Modules.Auth.Domain.Model;
using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Shared.Auth.Signup;
using Microsoft.EntityFrameworkCore;
using SharedEntitlementActivated = Kokenz.Web.Shared.Billing.Entitlements.Events.EntitlementActivated;
using SharedEntitlementExpired = Kokenz.Web.Shared.Billing.Entitlements.Events.EntitlementExpired;
using SharedEntitlementRevoked = Kokenz.Web.Shared.Billing.Entitlements.Events.EntitlementRevoked;
using SharedEntitlementTrialStarted = Kokenz.Web.Shared.Billing.Entitlements.Events.EntitlementTrialStarted;

namespace Kokenz.Web.Modules.Auth.App.Signup.Events;

/// <summary>
/// Updates account access to active when a billing entitlement is activated.
/// </summary>
public sealed class EntitlementActivatedHandler(IModuleDb db) : IEventHandler<SharedEntitlementActivated>
{
    /// <summary>
    /// Handles the integration event by applying the corresponding account access status.
    /// </summary>
    /// <param name="event">The integration event.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    public Task Handle(SharedEntitlementActivated @event, CancellationToken cancellationToken)
        => EntitlementAccessHelper.UpdateAccessAsync(
            db,
            @event.UserId,
            AccountAccessStatus.Active,
            "billing-entitlement-active",
            @event.OccurredOn,
            markSignupCompleted: true,
            cancellationToken);
}

/// <summary>
/// Updates account access to active when a billing entitlement trial starts.
/// </summary>
public sealed class EntitlementTrialStartedHandler(IModuleDb db) : IEventHandler<SharedEntitlementTrialStarted>
{
    /// <summary>
    /// Handles the integration event by applying the corresponding account access status.
    /// </summary>
    /// <param name="event">The integration event.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    public Task Handle(SharedEntitlementTrialStarted @event, CancellationToken cancellationToken)
        => EntitlementAccessHelper.UpdateAccessAsync(
            db,
            @event.UserId,
            AccountAccessStatus.Active,
            "billing-entitlement-trial",
            @event.OccurredOn,
            markSignupCompleted: true,
            cancellationToken);
}

/// <summary>
/// Updates account access to suspended when a billing entitlement expires.
/// </summary>
public sealed class EntitlementExpiredHandler(IModuleDb db) : IEventHandler<SharedEntitlementExpired>
{
    /// <summary>
    /// Handles the integration event by applying the corresponding account access status.
    /// </summary>
    /// <param name="event">The integration event.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    public Task Handle(SharedEntitlementExpired @event, CancellationToken cancellationToken)
        => EntitlementAccessHelper.UpdateAccessAsync(
            db,
            @event.UserId,
            AccountAccessStatus.Suspended,
            "billing-entitlement-expired",
            @event.OccurredOn,
            markSignupCompleted: false,
            cancellationToken);
}

/// <summary>
/// Updates account access to suspended when a billing entitlement is revoked.
/// </summary>
public sealed class EntitlementRevokedHandler(IModuleDb db) : IEventHandler<SharedEntitlementRevoked>
{
    /// <summary>
    /// Handles the integration event by applying the corresponding account access status.
    /// </summary>
    /// <param name="event">The integration event.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    public Task Handle(SharedEntitlementRevoked @event, CancellationToken cancellationToken)
        => EntitlementAccessHelper.UpdateAccessAsync(
            db,
            @event.UserId,
            AccountAccessStatus.Suspended,
            "billing-entitlement-revoked",
            @event.OccurredOn,
            markSignupCompleted: false,
            cancellationToken);
}

/// <summary>
/// Helper for applying account access updates in response to billing entitlement events.
/// </summary>
internal static class EntitlementAccessHelper
{
    /// <summary>
    /// Applies the requested access status for the user and optionally marks the most recent signup intent completed.
    /// </summary>
    public static async Task UpdateAccessAsync(
        IModuleDb db,
        Guid userId,
        AccountAccessStatus targetStatus,
        string reason,
        DateTimeOffset occurredOn,
        bool markSignupCompleted,
        CancellationToken cancellationToken)
    {
        var access = await db.AccountAccesses
            .FirstOrDefaultAsync(candidate => candidate.UserId == userId, cancellationToken);

        if (access is null)
        {
            if (targetStatus != AccountAccessStatus.Active)
            {
                return;
            }

            access = AccountAccess.Create(userId, AccountAccessStatus.Active, reason, checkoutSessionId: null, occurredOn);
            db.AccountAccesses.Add(access);
        }
        else if (access.Status != targetStatus)
        {
            access.SetStatus(targetStatus, reason, access.LastCheckoutSessionId, occurredOn);
        }

        if (markSignupCompleted)
        {
            var intent = await db.SignupIntents
                .Where(candidate => candidate.UserId == userId)
                .OrderByDescending(candidate => candidate.CreatedOn)
                .FirstOrDefaultAsync(cancellationToken);

            if (intent is not null && intent.Status != SignupIntentStatus.Completed)
            {
                intent.MarkCompleted();
            }
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
