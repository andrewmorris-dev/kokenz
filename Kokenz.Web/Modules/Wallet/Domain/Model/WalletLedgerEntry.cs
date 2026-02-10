using Kokenz.Web.Modules.Wallet.Domain.Events;
using Kokenz.Web.Platform.Core.Domain.Common;

namespace Kokenz.Web.Modules.Wallet.Domain.Model;

/// <summary>
/// Represents a single append-only token ledger entry (earn/spend/adjust).
/// </summary>
public sealed class WalletLedgerEntry : EntityWithAuditAndStatus<Guid>
{
    public Guid HouseholdId { get; private set; }
    public Guid ChildProfileId { get; private set; }
    public Guid ActorProfileId { get; private set; }

    /// <summary>
    /// A stable entry type identifier (ex: <c>adjustment</c>, <c>earned</c>, <c>spent</c>).
    /// </summary>
    public string EntryType { get; private set; } = string.Empty;

    /// <summary>
    /// The signed token amount for this entry. Positive means earned/granted; negative means spent/removed.
    /// </summary>
    public int Amount { get; private set; }

    /// <summary>
    /// Human-readable reason for the entry (audit/explainability).
    /// </summary>
    public string Reason { get; private set; } = string.Empty;

    /// <summary>
    /// When the ledger event occurred (UTC).
    /// </summary>
    public DateTimeOffset OccurredOnUtc { get; private set; }

    /// <summary>
    /// Balance after applying this entry.
    /// </summary>
    public int BalanceAfter { get; private set; }

    /// <summary>
    /// Optional idempotency reference (ex: chore-occurrence id, redemption id).
    /// </summary>
    public string? ReferenceType { get; private set; }
    public Guid? ReferenceId { get; private set; }

    public static WalletLedgerEntry Create(
        Guid householdId,
        Guid childProfileId,
        Guid actorProfileId,
        string entryType,
        int amount,
        string reason,
        DateTimeOffset occurredOnUtc,
        int balanceAfter,
        string? referenceType = null,
        Guid? referenceId = null)
    {
        if (householdId == Guid.Empty)
        {
            throw new ArgumentException("Household id is required.", nameof(householdId));
        }

        if (childProfileId == Guid.Empty)
        {
            throw new ArgumentException("Child profile id is required.", nameof(childProfileId));
        }

        if (actorProfileId == Guid.Empty)
        {
            throw new ArgumentException("Actor profile id is required.", nameof(actorProfileId));
        }

        if (string.IsNullOrWhiteSpace(entryType))
        {
            throw new ArgumentException("Entry type is required.", nameof(entryType));
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ArgumentException("Reason is required.", nameof(reason));
        }

        var entry = new WalletLedgerEntry
        {
            Id = Guid.CreateVersion7(),
            HouseholdId = householdId,
            ChildProfileId = childProfileId,
            ActorProfileId = actorProfileId,
            EntryType = entryType.Trim(),
            Amount = amount,
            Reason = reason.Trim(),
            OccurredOnUtc = occurredOnUtc,
            BalanceAfter = balanceAfter,
            ReferenceType = string.IsNullOrWhiteSpace(referenceType) ? null : referenceType.Trim(),
            ReferenceId = referenceId
        };

        entry.AddEvent(new WalletLedgerEntryCreated(
            entry.Id,
            entry.HouseholdId,
            entry.ChildProfileId,
            entry.ActorProfileId,
            entry.EntryType,
            entry.Amount,
            entry.BalanceAfter,
            entry.OccurredOnUtc,
            entry.ReferenceType,
            entry.ReferenceId));

        return entry;
    }

    public static class Rules
    {
        public const int EntryTypeMaxLength = 64;
        public const int ReasonMaxLength = 512;
        public const int ReferenceTypeMaxLength = 64;
    }
}
