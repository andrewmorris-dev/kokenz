namespace Kokenz.Web.Modules.Wallet.App.Problems;

public sealed class WalletAccountNotFoundException(Guid householdId, Guid childProfileId) : Exception
{
    public Guid HouseholdId { get; } = householdId;
    public Guid ChildProfileId { get; } = childProfileId;
}

public sealed class InsufficientTokenBalanceException(
    Guid householdId,
    Guid childProfileId,
    int currentBalance,
    int requestedDelta) : Exception
{
    public Guid HouseholdId { get; } = householdId;
    public Guid ChildProfileId { get; } = childProfileId;
    public int CurrentBalance { get; } = currentBalance;
    public int RequestedDelta { get; } = requestedDelta;
}

