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

public sealed class EntitlementActivatedHandler(IModuleDb db) : IEventHandler<SharedEntitlementActivated>
{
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

public sealed class EntitlementTrialStartedHandler(IModuleDb db) : IEventHandler<SharedEntitlementTrialStarted>
{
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

public sealed class EntitlementExpiredHandler(IModuleDb db) : IEventHandler<SharedEntitlementExpired>
{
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

public sealed class EntitlementRevokedHandler(IModuleDb db) : IEventHandler<SharedEntitlementRevoked>
{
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

internal static class EntitlementAccessHelper
{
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
