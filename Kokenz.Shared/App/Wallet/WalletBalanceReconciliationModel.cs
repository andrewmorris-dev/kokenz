namespace Kokenz.Shared.App.Wallet;

/// <summary>
/// Represents the outcome of reconciling a child's cached wallet balance from the append-only ledger.
/// </summary>
public sealed record WalletBalanceReconciliationModel(
    Guid ChildProfileId,
    int CachedBalanceBefore,
    int LedgerBalance,
    int CachedBalanceAfter,
    bool WasRepaired,
    Guid? LatestLedgerEntryId,
    int LedgerEntryCount,
    bool VerifiedLedger);

