namespace Kokenz.Web.Shared.Wallet.Redemptions;

public sealed record WalletRedemptionItem(
    Guid Id,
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

