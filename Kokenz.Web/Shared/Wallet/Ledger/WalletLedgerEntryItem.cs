namespace Kokenz.Web.Shared.Wallet.Ledger;

/// <summary>
/// A single wallet ledger entry returned in a ledger timeline.
/// </summary>
public sealed record WalletLedgerEntryItem(
    Guid Id,
    string EntryType,
    int Amount,
    int BalanceAfter,
    string Reason,
    Guid ActorProfileId,
    DateTimeOffset OccurredOnUtc,
    string? ReferenceType,
    Guid? ReferenceId);

