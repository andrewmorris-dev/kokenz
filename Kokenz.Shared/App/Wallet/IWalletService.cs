using Kokenz.Shared.Results;

namespace Kokenz.Shared.App.Wallet;

/// <summary>
/// UI-facing service for interacting with the token ledger system.
/// </summary>
/// <remarks>
/// The interface is shared so UI code can remain stable across execution modes (server vs WebAssembly).
/// Implementations may execute in-process on the server or use HTTP to call the Gateway BFF (<c>/api/gateway/*</c>).
/// </remarks>
public interface IWalletService
{
    Task<Result<WalletLedgerModel>> GetMyLedger(int take = 50, CancellationToken cancellationToken = default);

    Task<Result<WalletLedgerModel>> GetChildLedger(
        Guid childProfileId,
        int take = 50,
        CancellationToken cancellationToken = default);

    Task<Result<WalletAdjustmentResponse>> AdjustChildTokens(
        Guid childProfileId,
        int amount,
        string reason,
        string? referenceType = null,
        Guid? referenceId = null,
        CancellationToken cancellationToken = default);

    Task<Result<WalletBalanceReconciliationModel>> ReconcileChildBalance(
        Guid childProfileId,
        bool verifyLedger = true,
        CancellationToken cancellationToken = default);

    Task<Result<WalletRedemptionModel>> RedeemGoal(
        Guid goalId,
        CancellationToken cancellationToken = default);

    Task<Result<WalletRedemptionModel>> GrantGoalRedemption(
        Guid childProfileId,
        Guid goalId,
        int? tokensToCharge = null,
        string? overrideReason = null,
        CancellationToken cancellationToken = default);

    Task<Result<WalletRedemptionModel>> ApproveRedemption(
        Guid redemptionId,
        int? tokensToCharge = null,
        string? overrideReason = null,
        CancellationToken cancellationToken = default);

    Task<Result<WalletRedemptionModel>> RejectRedemption(
        Guid redemptionId,
        string? reason = null,
        CancellationToken cancellationToken = default);

    Task<Result<WalletRedemptionsListModel>> GetMyRedemptions(int take = 50, CancellationToken cancellationToken = default);

    Task<Result<WalletRedemptionsListModel>> GetChildRedemptions(
        Guid childProfileId,
        int take = 50,
        CancellationToken cancellationToken = default);

    Task<Result<WalletRedemptionsListModel>> GetPendingRedemptions(int take = 50, CancellationToken cancellationToken = default);
}
