using Kokenz.Web.Platform.Core.Domain.Common;

namespace Kokenz.Web.Modules.Wallet.Domain.Events;

/// <summary>
/// Domain event raised when a wallet account is created.
/// </summary>
public sealed record WalletAccountCreated(Guid WalletAccountId, Guid HouseholdId, Guid ChildProfileId) : Event;

/// <summary>
/// Domain event raised when a wallet ledger entry is created.
/// </summary>
public sealed record WalletLedgerEntryCreated(
    Guid LedgerEntryId,
    Guid HouseholdId,
    Guid ChildProfileId,
    Guid ActorProfileId,
    string EntryType,
    int Amount,
    int BalanceAfter,
    DateTimeOffset OccurredOnUtc,
    string? ReferenceType,
    Guid? ReferenceId) : Event;

