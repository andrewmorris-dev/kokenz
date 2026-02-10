using Kokenz.Web.Modules.Wallet.Data;
using Kokenz.Web.Modules.Wallet.Domain.Model;
using Kokenz.Web.Platform.Core.Eventing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SharedChoreTokensEarned = Kokenz.Web.Shared.Planning.Chores.Events.ChoreTokensEarned;

namespace Kokenz.Web.Modules.Wallet.App.Ledger.Events;

/// <summary>
/// Credits a child's wallet when the Planning module publishes a <see cref="SharedChoreTokensEarned"/> event.
/// </summary>
public sealed class ChoreTokensEarnedHandler(
    IModuleDb db,
    ILogger<ChoreTokensEarnedHandler> logger) : IEventHandler<SharedChoreTokensEarned>
{
    public async Task Handle(SharedChoreTokensEarned @event, CancellationToken cancellationToken)
    {
        if (@event.HouseholdId == Guid.Empty
            || @event.ChildProfileId == Guid.Empty
            || @event.OccurrenceId == Guid.Empty)
        {
            return;
        }

        // Chore completion should never be a debit; ignore invalid payloads defensively.
        if (@event.TokenAmount <= 0)
        {
            return;
        }

        var referenceType = WalletLedgerReferenceTypes.ChoreOccurrence;

        var alreadyCredited = await db.WalletLedgerEntries.AsNoTracking()
            .AnyAsync(
                candidate => candidate.ReferenceType == referenceType
                             && candidate.ReferenceId == @event.OccurrenceId,
                cancellationToken);

        if (alreadyCredited)
        {
            return;
        }

        var account = await db.WalletAccounts
            .SingleOrDefaultAsync(
                candidate => candidate.HouseholdId == @event.HouseholdId
                             && candidate.ChildProfileId == @event.ChildProfileId,
                cancellationToken);

        if (account is null)
        {
            account = WalletAccount.Create(@event.HouseholdId, @event.ChildProfileId);
            db.WalletAccounts.Add(account);
        }

        var currentBalance = account.Balance;

        int balanceAfter;
        checked
        {
            balanceAfter = currentBalance + @event.TokenAmount;
        }

        account.ApplyDelta(@event.TokenAmount);

        var actorProfileId = @event.ActorProfileId == Guid.Empty
            ? @event.ChildProfileId
            : @event.ActorProfileId;

        var entry = WalletLedgerEntry.Create(
            @event.HouseholdId,
            @event.ChildProfileId,
            actorProfileId,
            WalletLedgerEntryTypes.Earned,
            @event.TokenAmount,
            $"Chore approved: {@event.ChoreName}",
            @event.OccurredOnUtc,
            balanceAfter,
            referenceType,
            @event.OccurrenceId);

        db.WalletLedgerEntries.Add(entry);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
        {
            // Idempotency: if another worker processed the same event first, the unique reference index will reject it.
            var exists = await db.WalletLedgerEntries.AsNoTracking()
                .AnyAsync(
                    candidate => candidate.ReferenceType == referenceType
                                 && candidate.ReferenceId == @event.OccurrenceId,
                    cancellationToken);

            if (!exists)
            {
                throw;
            }

            if (logger.IsEnabled(LogLevel.Warning))
            {
                logger.LogWarning(ex, "Chore occurrence {OccurrenceId} already credited for child {ChildProfileId}.",
                    @event.OccurrenceId,
                    @event.ChildProfileId);
            }
        }
    }
}

