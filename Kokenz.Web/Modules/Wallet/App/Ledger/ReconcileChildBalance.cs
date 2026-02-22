using FluentValidation;
using Kokenz.Web.Modules.Wallet.Data;
using Kokenz.Web.Modules.Wallet.Domain.Model;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Wallet.App.Ledger;

/// <summary>
/// Maintenance use case that reconciles <see cref="WalletAccount.Balance"/> (a materialized cache) from the append-only ledger.
/// </summary>
/// <remarks>
/// This should be used sparingly (development/admin tooling). Normal workflows must always write ledger entries.
/// </remarks>
internal sealed class ReconcileChildBalance : Kokenz.Web.Shared.Wallet.Ledger.ReconcileChildBalance
{
    internal sealed class Handler(IModuleDb db, IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Response>
    {
        public async Task<Response> Execute(Request request, CancellationToken cancellationToken)
        {
            var householdId = RequireHouseholdId();
            _ = RequireProfileId();

            var childProfileId = request.ChildProfileId;

            var entryRows = await db.WalletLedgerEntries.AsNoTracking()
                .Where(e => e.HouseholdId == householdId && e.ChildProfileId == childProfileId)
                // Verify using append order, not event occurrence time.
                // OccurredOnUtc can be backdated (for example: imported or integration events),
                // while BalanceAfter reflects the order entries were appended.
                .OrderBy(e => e.CreatedOn)
                .ThenBy(e => e.Id)
                .Select(e => new
                {
                    e.Id,
                    e.Amount,
                    e.BalanceAfter
                })
                .ToListAsync(cancellationToken);

            var ledgerEntryCount = entryRows.Count;
            var latestLedgerEntryId = entryRows.Count > 0 ? entryRows[^1].Id : (Guid?)null;

            var verifiedLedger = request.VerifyLedger;

            var ledgerBalance = 0;
            if (ledgerEntryCount > 0)
            {
                if (verifiedLedger)
                {
                    var running = 0;
                    foreach (var entry in entryRows)
                    {
                        checked
                        {
                            running += entry.Amount;
                        }

                        if (running != entry.BalanceAfter)
                        {
                            throw new ApiProblemException(
                                StatusCodes.Status409Conflict,
                                "Ledger is inconsistent.",
                                $"Entry '{entry.Id:D}' has balance_after={entry.BalanceAfter} but expected {running}.",
                                code: "ledger_inconsistent");
                        }

                        if (running < 0)
                        {
                            throw new ApiProblemException(
                                StatusCodes.Status409Conflict,
                                "Ledger is inconsistent.",
                                $"Ledger derived balance became negative ({running}).",
                                code: "ledger_inconsistent");
                        }
                    }

                    ledgerBalance = running;
                }
                else
                {
                    ledgerBalance = entryRows[^1].BalanceAfter;
                }
            }

            if (ledgerBalance < 0)
            {
                throw new ApiProblemException(
                    StatusCodes.Status409Conflict,
                    "Ledger is inconsistent.",
                    $"Ledger derived balance cannot be negative ({ledgerBalance}).",
                    code: "ledger_inconsistent");
            }

            var account = await db.WalletAccounts
                .SingleOrDefaultAsync(
                    candidate => candidate.HouseholdId == householdId && candidate.ChildProfileId == childProfileId,
                    cancellationToken);

            var createdAccount = false;
            if (account is null)
            {
                // Avoid creating empty accounts when there is no evidence of activity. In most cases a wallet account
                // should already exist due to profile-created events, but this keeps the maintenance tool low-noise.
                if (ledgerEntryCount == 0)
                {
                    return new Response(
                        childProfileId,
                        CachedBalanceBefore: 0,
                        ledgerBalance,
                        CachedBalanceAfter: 0,
                        WasRepaired: false,
                        latestLedgerEntryId,
                        ledgerEntryCount,
                        verifiedLedger);
                }

                account = WalletAccount.Create(householdId, childProfileId);
                db.WalletAccounts.Add(account);
                createdAccount = true;
            }

            var cachedBefore = account.Balance;
            var wasRepaired = cachedBefore != ledgerBalance;

            if (wasRepaired)
            {
                // Reconcile by applying the delta required to match the ledger-derived balance.
                // This does not create a ledger entry because it is cache repair, not a business event.
                var delta = ledgerBalance - cachedBefore;
                account.ApplyDelta(delta);
            }

            if (wasRepaired || createdAccount)
            {
                await db.SaveChangesAsync(cancellationToken);
            }

            return new Response(
                childProfileId,
                CachedBalanceBefore: cachedBefore,
                ledgerBalance,
                CachedBalanceAfter: account.Balance,
                WasRepaired: wasRepaired,
                latestLedgerEntryId,
                ledgerEntryCount,
                verifiedLedger);
        }

        private Guid RequireHouseholdId()
        {
            if (Context.HouseholdId is not { } householdId || householdId == Guid.Empty)
            {
                throw new InvalidOperationException("Active household context is required.");
            }

            return householdId;
        }

        private Guid RequireProfileId()
        {
            if (Context.ProfileId is not { } profileId || profileId == Guid.Empty)
            {
                throw new InvalidOperationException("Active profile context is required.");
            }

            return profileId;
        }
    }

    internal sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(request => request.ChildProfileId)
                .NotEmpty();
        }
    }
}
