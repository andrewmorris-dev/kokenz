using Kokenz.Web.Modules.Wallet.Domain.Events;
using Kokenz.Web.Platform.Core.Domain.Common;

namespace Kokenz.Web.Modules.Wallet.Domain.Model;

/// <summary>
/// Represents a child's token account within a household.
/// </summary>
/// <remarks>
/// The balance is a materialized value derived from the append-only ledger. The ledger remains the source of truth.
/// </remarks>
public sealed class WalletAccount : EntityWithAuditAndStatus<Guid>
{
    public Guid HouseholdId { get; private set; }
    public Guid ChildProfileId { get; private set; }

    /// <summary>
    /// Current token balance (materialized).
    /// </summary>
    public int Balance { get; private set; }

    public static WalletAccount Create(Guid householdId, Guid childProfileId)
    {
        if (householdId == Guid.Empty)
        {
            throw new ArgumentException("Household id is required.", nameof(householdId));
        }

        if (childProfileId == Guid.Empty)
        {
            throw new ArgumentException("Child profile id is required.", nameof(childProfileId));
        }

        var account = new WalletAccount
        {
            Id = Guid.CreateVersion7(),
            HouseholdId = householdId,
            ChildProfileId = childProfileId,
            Balance = 0
        };

        account.AddEvent(new WalletAccountCreated(account.Id, account.HouseholdId, account.ChildProfileId));
        return account;
    }

    public int ApplyDelta(int amount, bool allowNegativeBalance = false)
    {
        checked
        {
            var next = Balance + amount;
            if (!allowNegativeBalance && next < 0)
            {
                throw new InvalidOperationException("Insufficient token balance.");
            }

            Balance = next;
            return Balance;
        }
    }
}
