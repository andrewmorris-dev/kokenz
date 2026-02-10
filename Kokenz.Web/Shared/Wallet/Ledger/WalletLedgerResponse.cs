namespace Kokenz.Web.Shared.Wallet.Ledger;

/// <summary>
/// Response containing a wallet balance and its ledger timeline.
/// </summary>
public sealed record WalletLedgerResponse(
    Guid ChildProfileId,
    int Balance,
    IReadOnlyList<WalletLedgerEntryItem> Entries);

