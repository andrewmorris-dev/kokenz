namespace Kokenz.Shared.App.Wallet;

public sealed record WalletLedgerEntryModel(
    Guid Id,
    string EntryType,
    int Amount,
    int BalanceAfter,
    string Reason,
    Guid ActorProfileId,
    DateTimeOffset OccurredOnUtc,
    string? ReferenceType,
    Guid? ReferenceId);

