namespace Kokenz.Shared.App.Wallet;

public sealed record WalletRedemptionItemModel(
    Guid RedemptionId,
    Guid ChildProfileId,
    Guid GoalId,
    string GoalName,
    int GoalTokenCost,
    bool RedemptionRequiresApproval,
    string Status,
    int? TokensCharged,
    Guid? LedgerEntryId,
    Guid RequestedByProfileId,
    DateTimeOffset RequestedOnUtc,
    Guid? DecidedByProfileId,
    DateTimeOffset? DecidedOnUtc,
    string? DecisionReason);

