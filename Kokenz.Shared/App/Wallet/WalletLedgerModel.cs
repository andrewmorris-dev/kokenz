namespace Kokenz.Shared.App.Wallet;

public sealed record WalletLedgerModel(
    Guid ChildProfileId,
    int Balance,
    IReadOnlyList<WalletLedgerEntryModel> Entries);

