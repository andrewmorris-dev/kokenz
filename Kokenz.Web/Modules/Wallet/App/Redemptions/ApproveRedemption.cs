using FluentValidation;
using Kokenz.Web.Modules.Wallet.App.Problems;
using Kokenz.Web.Modules.Wallet.Data;
using Kokenz.Web.Modules.Wallet.Domain.Model;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Wallet.App.Redemptions;

internal sealed class ApproveRedemption : Kokenz.Web.Shared.Wallet.Redemptions.ApproveRedemption
{
    internal sealed class Handler(IModuleDb db, IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Response>
    {
        public async Task<Response> Execute(Request request, CancellationToken cancellationToken)
        {
            var householdId = RequireHouseholdId();
            var parentProfileId = RequireProfileId();

            var redemption = await db.WalletRedemptions
                .SingleOrDefaultAsync(
                    candidate => candidate.Id == request.RedemptionId && candidate.HouseholdId == householdId,
                    cancellationToken);

            if (redemption is null)
            {
                throw new ApiProblemException(
                    StatusCodes.Status404NotFound,
                    "Redemption not found.",
                    $"Redemption '{request.RedemptionId:D}' was not found.",
                    code: "redemption_not_found");
            }

            if (redemption.Status != WalletRedemptionStatus.Pending)
            {
                throw new ApiProblemException(
                    StatusCodes.Status409Conflict,
                    "Redemption not pending.",
                    "Only pending redemptions can be approved.",
                    code: "redemption_not_pending");
            }

            var childProfileId = redemption.ChildProfileId;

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
            var goalCost = redemption.GoalTokenCost;
            int tokensToCharge;
            if (request.TokensToCharge is null)
            {
                // Default behavior: charge the full goal cost.
                //
                // If the child no longer has enough tokens, do not silently discount; force an explicit override + reason.
                tokensToCharge = goalCost;

                if (currentBalance < tokensToCharge)
                {
                    throw new InsufficientTokenBalanceException(
                        householdId,
                        childProfileId,
                        currentBalance,
                        requestedDelta: -tokensToCharge);
                }
            }
            else
            {
                tokensToCharge = request.TokensToCharge.Value;

                if (tokensToCharge < 0)
                {
                    throw new ApiProblemException(
                        StatusCodes.Status400BadRequest,
                        "Invalid redemption amount.",
                        "Tokens to charge cannot be negative.",
                        code: "invalid_tokens_to_charge");
                }

                if (tokensToCharge > goalCost)
                {
                    throw new ApiProblemException(
                        StatusCodes.Status400BadRequest,
                        "Invalid redemption amount.",
                        "Tokens to charge cannot exceed the goal token cost.",
                        code: "invalid_tokens_to_charge");
                }

                if (tokensToCharge > currentBalance)
                {
                    throw new InsufficientTokenBalanceException(
                        householdId,
                        childProfileId,
                        currentBalance,
                        requestedDelta: -tokensToCharge);
                }

                if (tokensToCharge != goalCost && string.IsNullOrWhiteSpace(request.OverrideReason))
                {
                    throw new ApiProblemException(
                        StatusCodes.Status400BadRequest,
                        "Override reason required.",
                        "A reason is required when overriding the default tokens-to-charge amount.",
                        code: "override_reason_required");
                }
            }

            var now = DateTimeOffset.UtcNow;

            account.ApplyDelta(-tokensToCharge);

            var entry = WalletLedgerEntry.Create(
                householdId,
                childProfileId,
                actorProfileId: parentProfileId,
                WalletLedgerEntryTypes.Spent,
                amount: -tokensToCharge,
                reason: $"Approved goal redemption: {redemption.GoalName}",
                occurredOnUtc: now,
                balanceAfter: account.Balance,
                referenceType: WalletLedgerReferenceTypes.Redemption,
                referenceId: redemption.Id);

            db.WalletLedgerEntries.Add(entry);
            redemption.Approve(parentProfileId, now, tokensToCharge, entry.Id, request.OverrideReason);

            await db.SaveChangesAsync(cancellationToken);

            return new Response(new Kokenz.Web.Shared.Wallet.Redemptions.WalletRedemptionResponse(
                redemption.Id,
                redemption.ChildProfileId,
                redemption.GoalId,
                redemption.GoalName,
                redemption.GoalTokenCost,
                redemption.RedemptionRequiresApproval,
                Kokenz.Web.Shared.Wallet.Redemptions.WalletRedemptionStatusValues.Approved,
                TokensCharged: tokensToCharge,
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
            RuleFor(request => request.RedemptionId)
                .NotEmpty();

            When(request => request.TokensToCharge is not null, () =>
            {
                RuleFor(request => request.TokensToCharge)
                    .GreaterThanOrEqualTo(0);
            });

            When(request => request.OverrideReason is not null, () =>
            {
                RuleFor(request => request.OverrideReason)
                    .NotEmpty()
                    .Must(value => !string.IsNullOrWhiteSpace(value))
                    .MaximumLength(WalletRedemption.Rules.DecisionReasonMaxLength);
            });
        }
    }
}
