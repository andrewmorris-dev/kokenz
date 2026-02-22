using Kokenz.Web.Platform.Core.Domain.Common;

namespace Kokenz.Web.Modules.Wallet.Domain.Model;

/// <summary>
/// Represents a goal redemption request (pending) or a completed redemption (approved/rejected).
/// </summary>
/// <remarks>
/// Wallet redemptions are the business record for why tokens were spent; the ledger entry is the financial record.
/// </remarks>
public sealed class WalletRedemption : EntityWithAuditAndStatus<Guid>
{
    public Guid HouseholdId { get; private set; }
    public Guid ChildProfileId { get; private set; }
    public Guid RequestedByProfileId { get; private set; }

    public Guid GoalId { get; private set; }
    public string GoalName { get; private set; } = string.Empty;
    public int GoalTokenCost { get; private set; }
    public bool RedemptionRequiresApproval { get; private set; }

    public WalletRedemptionStatus Status { get; private set; }

    public Guid? DecidedByProfileId { get; private set; }
    public DateTimeOffset? DecidedOnUtc { get; private set; }
    public string? DecisionReason { get; private set; }

    /// <summary>
    /// The number of tokens charged for this redemption when approved; otherwise <c>null</c>.
    /// </summary>
    public int? TokensCharged { get; private set; }

    /// <summary>
    /// The ledger entry id created when the redemption is approved; otherwise <c>null</c>.
    /// </summary>
    public Guid? LedgerEntryId { get; private set; }

    public static WalletRedemption CreatePending(
        Guid householdId,
        Guid childProfileId,
        Guid requestedByProfileId,
        Guid goalId,
        string goalName,
        int goalTokenCost,
        bool redemptionRequiresApproval)
    {
        EnsureRequiredIds(householdId, childProfileId, requestedByProfileId, goalId);
        var normalizedName = NormalizeGoalName(goalName);

        if (goalTokenCost < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(goalTokenCost), "Goal token cost cannot be negative.");
        }

        return new WalletRedemption
        {
            Id = Guid.CreateVersion7(),
            HouseholdId = householdId,
            ChildProfileId = childProfileId,
            RequestedByProfileId = requestedByProfileId,
            GoalId = goalId,
            GoalName = normalizedName,
            GoalTokenCost = goalTokenCost,
            RedemptionRequiresApproval = redemptionRequiresApproval,
            Status = WalletRedemptionStatus.Pending
        };
    }

    public static WalletRedemption CreateApproved(
        Guid householdId,
        Guid childProfileId,
        Guid requestedByProfileId,
        Guid goalId,
        string goalName,
        int goalTokenCost,
        bool redemptionRequiresApproval,
        Guid decidedByProfileId,
        DateTimeOffset decidedOnUtc,
        int tokensCharged,
        Guid? ledgerEntryId,
        string? decisionReason = null)
    {
        EnsureRequiredIds(householdId, childProfileId, requestedByProfileId, goalId);

        if (decidedByProfileId == Guid.Empty)
        {
            throw new ArgumentException("Decided by profile id is required.", nameof(decidedByProfileId));
        }

        var normalizedName = NormalizeGoalName(goalName);

        if (goalTokenCost < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(goalTokenCost), "Goal token cost cannot be negative.");
        }

        if (tokensCharged < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(tokensCharged), "Tokens charged cannot be negative.");
        }

        if (tokensCharged > goalTokenCost)
        {
            throw new ArgumentOutOfRangeException(nameof(tokensCharged), "Tokens charged cannot exceed the goal token cost.");
        }

        EnsureOverrideReasonWhenDiscounted(tokensCharged, goalTokenCost, decisionReason);

        var normalizedReason = NormalizeDecisionReason(decisionReason);

        return new WalletRedemption
        {
            Id = Guid.CreateVersion7(),
            HouseholdId = householdId,
            ChildProfileId = childProfileId,
            RequestedByProfileId = requestedByProfileId,
            GoalId = goalId,
            GoalName = normalizedName,
            GoalTokenCost = goalTokenCost,
            RedemptionRequiresApproval = redemptionRequiresApproval,
            Status = WalletRedemptionStatus.Approved,
            DecidedByProfileId = decidedByProfileId,
            DecidedOnUtc = decidedOnUtc,
            DecisionReason = normalizedReason,
            TokensCharged = tokensCharged,
            LedgerEntryId = ledgerEntryId
        };
    }

    public void Approve(Guid decidedByProfileId, DateTimeOffset nowUtc, int tokensCharged, Guid? ledgerEntryId, string? decisionReason)
    {
        if (Status != WalletRedemptionStatus.Pending)
        {
            throw new InvalidOperationException("Only pending redemptions can be approved.");
        }

        if (decidedByProfileId == Guid.Empty)
        {
            throw new ArgumentException("Decided by profile id is required.", nameof(decidedByProfileId));
        }

        if (tokensCharged < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(tokensCharged), "Tokens charged cannot be negative.");
        }

        if (tokensCharged > GoalTokenCost)
        {
            throw new ArgumentOutOfRangeException(nameof(tokensCharged), "Tokens charged cannot exceed the goal token cost.");
        }

        EnsureOverrideReasonWhenDiscounted(tokensCharged, GoalTokenCost, decisionReason);

        Status = WalletRedemptionStatus.Approved;
        DecidedByProfileId = decidedByProfileId;
        DecidedOnUtc = nowUtc;
        DecisionReason = NormalizeDecisionReason(decisionReason);
        TokensCharged = tokensCharged;
        LedgerEntryId = ledgerEntryId;
    }

    public void Reject(Guid decidedByProfileId, DateTimeOffset nowUtc, string? decisionReason)
    {
        if (Status != WalletRedemptionStatus.Pending)
        {
            throw new InvalidOperationException("Only pending redemptions can be rejected.");
        }

        if (decidedByProfileId == Guid.Empty)
        {
            throw new ArgumentException("Decided by profile id is required.", nameof(decidedByProfileId));
        }

        Status = WalletRedemptionStatus.Rejected;
        DecidedByProfileId = decidedByProfileId;
        DecidedOnUtc = nowUtc;
        DecisionReason = NormalizeDecisionReason(decisionReason);
        TokensCharged = null;
        LedgerEntryId = null;
    }

    private static void EnsureRequiredIds(Guid householdId, Guid childProfileId, Guid requestedByProfileId, Guid goalId)
    {
        if (householdId == Guid.Empty)
        {
            throw new ArgumentException("Household id is required.", nameof(householdId));
        }

        if (childProfileId == Guid.Empty)
        {
            throw new ArgumentException("Child profile id is required.", nameof(childProfileId));
        }

        if (requestedByProfileId == Guid.Empty)
        {
            throw new ArgumentException("Requested by profile id is required.", nameof(requestedByProfileId));
        }

        if (goalId == Guid.Empty)
        {
            throw new ArgumentException("Goal id is required.", nameof(goalId));
        }
    }

    private static string NormalizeGoalName(string goalName)
    {
        if (string.IsNullOrWhiteSpace(goalName))
        {
            throw new ArgumentException("Goal name is required.", nameof(goalName));
        }

        var trimmed = goalName.Trim();
        if (trimmed.Length > Rules.GoalNameMaxLength)
        {
            throw new ArgumentException($"Goal name cannot exceed {Rules.GoalNameMaxLength} characters.", nameof(goalName));
        }

        return trimmed;
    }

    private static string? NormalizeDecisionReason(string? decisionReason)
    {
        if (string.IsNullOrWhiteSpace(decisionReason))
        {
            return null;
        }

        var trimmed = decisionReason.Trim();
        if (trimmed.Length > Rules.DecisionReasonMaxLength)
        {
            throw new ArgumentException(
                $"Decision reason cannot exceed {Rules.DecisionReasonMaxLength} characters.",
                nameof(decisionReason));
        }

        return trimmed;
    }

    private static void EnsureOverrideReasonWhenDiscounted(int tokensCharged, int goalTokenCost, string? decisionReason)
    {
        if (tokensCharged == goalTokenCost)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(decisionReason))
        {
            throw new ArgumentException(
                "A decision reason is required when approving a redemption with discounted tokens.",
                nameof(decisionReason));
        }
    }

    public static class Rules
    {
        public const int GoalNameMaxLength = 200;
        public const int DecisionReasonMaxLength = 512;
    }
}
