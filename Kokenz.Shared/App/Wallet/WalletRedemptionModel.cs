namespace Kokenz.Shared.App.Wallet;

public sealed record WalletRedemptionModel(
    Guid RedemptionId,
    Guid ChildProfileId,
    Guid GoalId,
    string GoalName,
    int GoalTokenCost,
    bool RedemptionRequiresApproval,
    string Status,
    int? TokensCharged,
    Guid? LedgerEntryId,
    int Balance);

