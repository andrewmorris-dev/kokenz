using Kokenz.Shared.App.Wallet;
using Kokenz.Shared.Results;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using SharedGetGoalById = Kokenz.Web.Shared.Planning.Goals.GetGoalById;
using SharedAdjustChildTokens = Kokenz.Web.Shared.Wallet.Ledger.AdjustChildTokens;
using SharedGetChildWalletLedger = Kokenz.Web.Shared.Wallet.Ledger.GetChildWalletLedger;
using SharedGetMyWalletLedger = Kokenz.Web.Shared.Wallet.Ledger.GetMyWalletLedger;
using SharedReconcileChildBalance = Kokenz.Web.Shared.Wallet.Ledger.ReconcileChildBalance;
using SharedApproveRedemption = Kokenz.Web.Shared.Wallet.Redemptions.ApproveRedemption;
using SharedGetChildRedemptions = Kokenz.Web.Shared.Wallet.Redemptions.GetChildRedemptions;
using SharedGetMyRedemptions = Kokenz.Web.Shared.Wallet.Redemptions.GetMyRedemptions;
using SharedGetPendingRedemptions = Kokenz.Web.Shared.Wallet.Redemptions.GetPendingRedemptions;
using SharedGrantGoalRedemption = Kokenz.Web.Shared.Wallet.Redemptions.GrantGoalRedemption;
using SharedRejectRedemption = Kokenz.Web.Shared.Wallet.Redemptions.RejectRedemption;
using SharedRedeemGoal = Kokenz.Web.Shared.Wallet.Redemptions.RedeemGoal;

namespace Kokenz.Web.Modules.Gateway.Services;

/// <summary>
/// Gateway (BFF) implementation of <see cref="IWalletService"/> for interacting with the token ledger.
/// </summary>
public sealed class WalletService(
    HandlerInvoker handler,
    IEnumerable<IExceptionProblemMapper> problemMappers) : IWalletService
{
    public async Task<Result<WalletLedgerModel>> GetMyLedger(int take = 50, CancellationToken cancellationToken = default)
    {
        SharedGetMyWalletLedger.Response response;

        try
        {
            response = await handler.Execute<SharedGetMyWalletLedger.Request, SharedGetMyWalletLedger.Response>(
                new SharedGetMyWalletLedger.Request(take),
                cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return GatewayResultMapper.FromException<WalletLedgerModel>(
                ex,
                problemMappers,
                fallbackTitle: "Failed to load wallet ledger.");
        }

        return Result<WalletLedgerModel>.Success(MapLedger(response.Ledger));
    }

    public async Task<Result<WalletLedgerModel>> GetChildLedger(
        Guid childProfileId,
        int take = 50,
        CancellationToken cancellationToken = default)
    {
        SharedGetChildWalletLedger.Response response;

        try
        {
            response = await handler.Execute<SharedGetChildWalletLedger.Request, SharedGetChildWalletLedger.Response>(
                new SharedGetChildWalletLedger.Request(childProfileId, take),
                cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return GatewayResultMapper.FromException<WalletLedgerModel>(
                ex,
                problemMappers,
                fallbackTitle: "Failed to load child wallet ledger.");
        }

        return Result<WalletLedgerModel>.Success(MapLedger(response.Ledger));
    }

    public async Task<Result<WalletAdjustmentResponse>> AdjustChildTokens(
        Guid childProfileId,
        int amount,
        string reason,
        string? referenceType = null,
        Guid? referenceId = null,
        CancellationToken cancellationToken = default)
    {
        SharedAdjustChildTokens.Response response;

        try
        {
            response = await handler.Execute<SharedAdjustChildTokens.Request, SharedAdjustChildTokens.Response>(
                new SharedAdjustChildTokens.Request(childProfileId, amount, reason, referenceType, referenceId),
                cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return GatewayResultMapper.FromException<WalletAdjustmentResponse>(
                ex,
                problemMappers,
                fallbackTitle: "Failed to adjust tokens.");
        }

        return Result<WalletAdjustmentResponse>.Success(new WalletAdjustmentResponse(response.LedgerEntryId, response.Balance));
    }

    public async Task<Result<WalletBalanceReconciliationModel>> ReconcileChildBalance(
        Guid childProfileId,
        bool verifyLedger = true,
        CancellationToken cancellationToken = default)
    {
        SharedReconcileChildBalance.Response response;

        try
        {
            response = await handler.Execute<SharedReconcileChildBalance.Request, SharedReconcileChildBalance.Response>(
                new SharedReconcileChildBalance.Request(childProfileId, verifyLedger),
                cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return GatewayResultMapper.FromException<WalletBalanceReconciliationModel>(
                ex,
                problemMappers,
                fallbackTitle: "Failed to reconcile wallet balance.");
        }

        return Result<WalletBalanceReconciliationModel>.Success(new WalletBalanceReconciliationModel(
            response.ChildProfileId,
            response.CachedBalanceBefore,
            response.LedgerBalance,
            response.CachedBalanceAfter,
            response.WasRepaired,
            response.LatestLedgerEntryId,
            response.LedgerEntryCount,
            response.VerifiedLedger));
    }

    public async Task<Result<WalletRedemptionModel>> RedeemGoal(Guid goalId, CancellationToken cancellationToken = default)
    {
        SharedGetGoalById.Response goalResponse;
        try
        {
            goalResponse = await handler.Execute<SharedGetGoalById.Request, SharedGetGoalById.Response>(
                new SharedGetGoalById.Request(goalId),
                cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return GatewayResultMapper.FromException<WalletRedemptionModel>(
                ex,
                problemMappers,
                fallbackTitle: "Failed to redeem goal.");
        }

        SharedRedeemGoal.Response redemptionResponse;
        try
        {
            var goal = goalResponse.Goal;
            redemptionResponse = await handler.Execute<SharedRedeemGoal.Request, SharedRedeemGoal.Response>(
                new SharedRedeemGoal.Request(
                    goal.GoalId,
                    goal.Name,
                    goal.TokenCost,
                    goal.RedemptionRequiresApproval),
                cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return GatewayResultMapper.FromException<WalletRedemptionModel>(
                ex,
                problemMappers,
                fallbackTitle: "Failed to redeem goal.");
        }

        return Result<WalletRedemptionModel>.Success(MapRedemption(redemptionResponse.Redemption));
    }

    public async Task<Result<WalletRedemptionModel>> GrantGoalRedemption(
        Guid childProfileId,
        Guid goalId,
        int? tokensToCharge = null,
        string? overrideReason = null,
        CancellationToken cancellationToken = default)
    {
        SharedGetGoalById.Response goalResponse;
        try
        {
            goalResponse = await handler.Execute<SharedGetGoalById.Request, SharedGetGoalById.Response>(
                new SharedGetGoalById.Request(goalId),
                cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return GatewayResultMapper.FromException<WalletRedemptionModel>(
                ex,
                problemMappers,
                fallbackTitle: "Failed to grant redemption.");
        }

        SharedGrantGoalRedemption.Response redemptionResponse;
        try
        {
            var goal = goalResponse.Goal;
            redemptionResponse = await handler.Execute<SharedGrantGoalRedemption.Request, SharedGrantGoalRedemption.Response>(
                new SharedGrantGoalRedemption.Request(
                    childProfileId,
                    goal.GoalId,
                    goal.Name,
                    goal.TokenCost,
                    goal.RedemptionRequiresApproval,
                    tokensToCharge,
                    overrideReason),
                cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return GatewayResultMapper.FromException<WalletRedemptionModel>(
                ex,
                problemMappers,
                fallbackTitle: "Failed to grant redemption.");
        }

        return Result<WalletRedemptionModel>.Success(MapRedemption(redemptionResponse.Redemption));
    }

    public async Task<Result<WalletRedemptionModel>> ApproveRedemption(
        Guid redemptionId,
        int? tokensToCharge = null,
        string? overrideReason = null,
        CancellationToken cancellationToken = default)
    {
        SharedApproveRedemption.Response response;

        try
        {
            response = await handler.Execute<SharedApproveRedemption.Request, SharedApproveRedemption.Response>(
                new SharedApproveRedemption.Request(redemptionId, tokensToCharge, overrideReason),
                cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return GatewayResultMapper.FromException<WalletRedemptionModel>(
                ex,
                problemMappers,
                fallbackTitle: "Failed to approve redemption.");
        }

        return Result<WalletRedemptionModel>.Success(MapRedemption(response.Redemption));
    }

    public async Task<Result<WalletRedemptionModel>> RejectRedemption(
        Guid redemptionId,
        string? reason = null,
        CancellationToken cancellationToken = default)
    {
        SharedRejectRedemption.Response response;

        try
        {
            response = await handler.Execute<SharedRejectRedemption.Request, SharedRejectRedemption.Response>(
                new SharedRejectRedemption.Request(redemptionId, reason),
                cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return GatewayResultMapper.FromException<WalletRedemptionModel>(
                ex,
                problemMappers,
                fallbackTitle: "Failed to reject redemption.");
        }

        return Result<WalletRedemptionModel>.Success(MapRedemption(response.Redemption));
    }

    public async Task<Result<WalletRedemptionsListModel>> GetMyRedemptions(int take = 50, CancellationToken cancellationToken = default)
    {
        SharedGetMyRedemptions.Response response;

        try
        {
            response = await handler.Execute<SharedGetMyRedemptions.Request, SharedGetMyRedemptions.Response>(
                new SharedGetMyRedemptions.Request(take),
                cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return GatewayResultMapper.FromException<WalletRedemptionsListModel>(
                ex,
                problemMappers,
                fallbackTitle: "Failed to load redemptions.");
        }

        var items = response.Redemptions
            .Select(MapRedemptionItem)
            .ToList();

        return Result<WalletRedemptionsListModel>.Success(new WalletRedemptionsListModel(items));
    }

    public async Task<Result<WalletRedemptionsListModel>> GetChildRedemptions(
        Guid childProfileId,
        int take = 50,
        CancellationToken cancellationToken = default)
    {
        SharedGetChildRedemptions.Response response;

        try
        {
            response = await handler.Execute<SharedGetChildRedemptions.Request, SharedGetChildRedemptions.Response>(
                new SharedGetChildRedemptions.Request(childProfileId, take),
                cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return GatewayResultMapper.FromException<WalletRedemptionsListModel>(
                ex,
                problemMappers,
                fallbackTitle: "Failed to load child redemptions.");
        }

        var items = response.Redemptions
            .Select(MapRedemptionItem)
            .ToList();

        return Result<WalletRedemptionsListModel>.Success(new WalletRedemptionsListModel(items));
    }

    public async Task<Result<WalletRedemptionsListModel>> GetPendingRedemptions(int take = 50, CancellationToken cancellationToken = default)
    {
        SharedGetPendingRedemptions.Response response;

        try
        {
            response = await handler.Execute<SharedGetPendingRedemptions.Request, SharedGetPendingRedemptions.Response>(
                new SharedGetPendingRedemptions.Request(take),
                cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return GatewayResultMapper.FromException<WalletRedemptionsListModel>(
                ex,
                problemMappers,
                fallbackTitle: "Failed to load pending redemptions.");
        }

        var items = response.Redemptions
            .Select(MapRedemptionItem)
            .ToList();

        return Result<WalletRedemptionsListModel>.Success(new WalletRedemptionsListModel(items));
    }

    private static WalletLedgerModel MapLedger(Kokenz.Web.Shared.Wallet.Ledger.WalletLedgerResponse ledger)
    {
        var entries = ledger.Entries
            .Select(entry => new WalletLedgerEntryModel(
                entry.Id,
                entry.EntryType,
                entry.Amount,
                entry.BalanceAfter,
                entry.Reason,
                entry.ActorProfileId,
                entry.OccurredOnUtc,
                entry.ReferenceType,
                entry.ReferenceId))
            .ToList();

        return new WalletLedgerModel(ledger.ChildProfileId, ledger.Balance, entries);
    }

    private static WalletRedemptionModel MapRedemption(Kokenz.Web.Shared.Wallet.Redemptions.WalletRedemptionResponse redemption)
        => new(
            redemption.RedemptionId,
            redemption.ChildProfileId,
            redemption.GoalId,
            redemption.GoalName,
            redemption.GoalTokenCost,
            redemption.RedemptionRequiresApproval,
            redemption.Status,
            redemption.TokensCharged,
            redemption.LedgerEntryId,
            redemption.Balance);

    private static WalletRedemptionItemModel MapRedemptionItem(Kokenz.Web.Shared.Wallet.Redemptions.WalletRedemptionItem item)
        => new(
            item.Id,
            item.ChildProfileId,
            item.GoalId,
            item.GoalName,
            item.GoalTokenCost,
            item.RedemptionRequiresApproval,
            item.Status,
            item.TokensCharged,
            item.LedgerEntryId,
            item.RequestedByProfileId,
            item.RequestedOnUtc,
            item.DecidedByProfileId,
            item.DecidedOnUtc,
            item.DecisionReason);
}
