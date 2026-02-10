namespace Kokenz.Web.Shared.Wallet.Redemptions;

public sealed record WalletRedemptionResponse(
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

