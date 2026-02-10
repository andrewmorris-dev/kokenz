using FluentValidation;
using Kokenz.Web.Modules.Wallet.App.Problems;
using Kokenz.Web.Modules.Wallet.Data;
using Kokenz.Web.Modules.Wallet.Domain.Model;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Wallet.App.Redemptions;

/// <summary>
/// Wallet module use case for redeeming a goal as a child.
/// </summary>
internal sealed class RedeemGoal : Kokenz.Web.Shared.Wallet.Redemptions.RedeemGoal
{
    internal sealed class Handler(IModuleDb db, IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Response>
    {
        public async Task<Response> Execute(Request request, CancellationToken cancellationToken)
        {
            var householdId = RequireHouseholdId();
            var childProfileId = RequireProfileId();

            var account = await db.WalletAccounts
                .SingleOrDefaultAsync(
                    candidate => candidate.HouseholdId == householdId && candidate.ChildProfileId == childProfileId,
                    cancellationToken);

            if (account is null)
            {
                account = WalletAccount.Create(householdId, childProfileId);
                db.WalletAccounts.Add(account);
            }

            var currentBalance = account.Balance;
            var goalCost = request.GoalTokenCost;

            if (currentBalance < goalCost)
            {
                throw new InsufficientTokenBalanceException(householdId, childProfileId, currentBalance, requestedDelta: -goalCost);
            }

            var redemption = WalletRedemption.CreatePending(
                householdId,
                childProfileId,
                requestedByProfileId: childProfileId,
                request.GoalId,
                request.GoalName,
                goalCost,
                request.RedemptionRequiresApproval);

            db.WalletRedemptions.Add(redemption);

            if (request.RedemptionRequiresApproval)
            {
                await db.SaveChangesAsync(cancellationToken);

                return new Response(new Kokenz.Web.Shared.Wallet.Redemptions.WalletRedemptionResponse(
                    redemption.Id,
                    redemption.ChildProfileId,
                    redemption.GoalId,
                    redemption.GoalName,
                    redemption.GoalTokenCost,
                    redemption.RedemptionRequiresApproval,
                    Kokenz.Web.Shared.Wallet.Redemptions.WalletRedemptionStatusValues.Pending,
                    TokensCharged: null,
                    LedgerEntryId: null,
                    Balance: account.Balance));
            }

            // Auto-approve: debit immediately.
            var tokensCharged = goalCost;
            account.ApplyDelta(-tokensCharged);

            var entry = WalletLedgerEntry.Create(
                householdId,
                childProfileId,
                actorProfileId: childProfileId,
                WalletLedgerEntryTypes.Spent,
                amount: -tokensCharged,
                reason: $"Redeemed goal: {request.GoalName}",
                occurredOnUtc: DateTimeOffset.UtcNow,
                balanceAfter: account.Balance,
                referenceType: WalletLedgerReferenceTypes.Redemption,
                referenceId: redemption.Id);

            db.WalletLedgerEntries.Add(entry);
            redemption.Approve(childProfileId, DateTimeOffset.UtcNow, tokensCharged, entry.Id, decisionReason: null);

            await db.SaveChangesAsync(cancellationToken);

            return new Response(new Kokenz.Web.Shared.Wallet.Redemptions.WalletRedemptionResponse(
                redemption.Id,
                redemption.ChildProfileId,
                redemption.GoalId,
                redemption.GoalName,
                redemption.GoalTokenCost,
                redemption.RedemptionRequiresApproval,
                Kokenz.Web.Shared.Wallet.Redemptions.WalletRedemptionStatusValues.Approved,
                TokensCharged: tokensCharged,
                LedgerEntryId: entry.Id,
                Balance: account.Balance));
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
            RuleFor(request => request.GoalId)
                .NotEmpty();

            RuleFor(request => request.GoalName)
                .NotEmpty()
                .Must(value => !string.IsNullOrWhiteSpace(value))
                .MaximumLength(WalletRedemption.Rules.GoalNameMaxLength);

            RuleFor(request => request.GoalTokenCost)
                .GreaterThanOrEqualTo(0);
        }
    }
}

