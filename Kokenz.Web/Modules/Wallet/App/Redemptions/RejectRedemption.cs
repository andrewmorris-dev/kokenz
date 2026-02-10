using FluentValidation;
using Kokenz.Web.Modules.Wallet.Data;
using Kokenz.Web.Modules.Wallet.Domain.Model;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Wallet.App.Redemptions;

internal sealed class RejectRedemption : Kokenz.Web.Shared.Wallet.Redemptions.RejectRedemption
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
                    "Only pending redemptions can be rejected.",
                    code: "redemption_not_pending");
            }

            var now = DateTimeOffset.UtcNow;
            redemption.Reject(parentProfileId, now, request.Reason);

            await db.SaveChangesAsync(cancellationToken);

            // Rejection does not change the wallet balance.
            var account = await db.WalletAccounts.AsNoTracking()
                .SingleOrDefaultAsync(
                    candidate => candidate.HouseholdId == householdId && candidate.ChildProfileId == redemption.ChildProfileId,
                    cancellationToken);

            var balance = account?.Balance ?? 0;

            return new Response(new Kokenz.Web.Shared.Wallet.Redemptions.WalletRedemptionResponse(
                redemption.Id,
                redemption.ChildProfileId,
                redemption.GoalId,
                redemption.GoalName,
                redemption.GoalTokenCost,
                redemption.RedemptionRequiresApproval,
                Kokenz.Web.Shared.Wallet.Redemptions.WalletRedemptionStatusValues.Rejected,
                TokensCharged: null,
                LedgerEntryId: null,
                Balance: balance));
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

            When(request => request.Reason is not null, () =>
            {
                RuleFor(request => request.Reason)
                    .NotEmpty()
                    .Must(value => !string.IsNullOrWhiteSpace(value))
                    .MaximumLength(WalletRedemption.Rules.DecisionReasonMaxLength);
            });
        }
    }
}

