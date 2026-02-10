using Kokenz.Web.Modules.Wallet.Data;
using Kokenz.Web.Modules.Wallet.Domain.Model;
using Kokenz.Web.Platform.Core.Handler;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Wallet.App.Redemptions;

internal sealed class GetMyRedemptions : Kokenz.Web.Shared.Wallet.Redemptions.GetMyRedemptions
{
    internal sealed class Handler(IModuleDb db, IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Response>
    {
        public async Task<Response> Execute(Request request, CancellationToken cancellationToken)
        {
            var householdId = RequireHouseholdId();
            var childProfileId = RequireProfileId();

            var take = request.Take <= 0 ? 50 : request.Take;

            var rows = await db.WalletRedemptions.AsNoTracking()
                .Where(x => x.HouseholdId == householdId && x.ChildProfileId == childProfileId)
                .OrderByDescending(x => x.CreatedOn)
                .Take(take)
                .Select(x => new
                {
                    x.Id,
                    x.ChildProfileId,
                    x.GoalId,
                    x.GoalName,
                    x.GoalTokenCost,
                    x.RedemptionRequiresApproval,
                    x.Status,
                    x.TokensCharged,
                    x.LedgerEntryId,
                    x.RequestedByProfileId,
                    RequestedOnUtc = x.CreatedOn,
                    x.DecidedByProfileId,
                    x.DecidedOnUtc,
                    x.DecisionReason
                })
                .ToListAsync(cancellationToken);

            var redemptions = rows
                .Select(x => new Kokenz.Web.Shared.Wallet.Redemptions.WalletRedemptionItem(
                    x.Id,
                    x.ChildProfileId,
                    x.GoalId,
                    x.GoalName,
                    x.GoalTokenCost,
                    x.RedemptionRequiresApproval,
                    MapStatus(x.Status),
                    x.TokensCharged,
                    x.LedgerEntryId,
                    x.RequestedByProfileId,
                    x.RequestedOnUtc,
                    x.DecidedByProfileId,
                    x.DecidedOnUtc,
                    x.DecisionReason))
                .ToList();

            return new Response(redemptions);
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

        private static string MapStatus(WalletRedemptionStatus status) =>
            status switch
            {
                WalletRedemptionStatus.Pending => Kokenz.Web.Shared.Wallet.Redemptions.WalletRedemptionStatusValues.Pending,
                WalletRedemptionStatus.Approved => Kokenz.Web.Shared.Wallet.Redemptions.WalletRedemptionStatusValues.Approved,
                WalletRedemptionStatus.Rejected => Kokenz.Web.Shared.Wallet.Redemptions.WalletRedemptionStatusValues.Rejected,
                _ => status.ToString()
            };
    }
}

