using Kokenz.Web.Modules.Planning.Domain.Events;
using Kokenz.Web.Platform.Core.Domain.Common;

namespace Kokenz.Web.Modules.Planning.Domain.Model;

/// <summary>
/// Represents a single scheduled chore occurrence (one instance in time) for a child.
/// </summary>
public sealed class ChoreOccurrence : EntityWithAuditAndStatus<Guid>
{
    public Guid HouseholdId { get; private set; }
    public Guid AssignmentId { get; private set; }
    public Guid ChildProfileId { get; private set; }

    public string ChoreName { get; private set; } = string.Empty;
    public int TokenAmount { get; private set; }
    public bool RequiresApproval { get; private set; }

    public DateTimeOffset DueAtUtc { get; private set; }
    public DateTimeOffset OpensAtUtc { get; private set; }
    public DateTimeOffset ClosesAtUtc { get; private set; }

    public ChoreOccurrenceStatus Status { get; private set; } = ChoreOccurrenceStatus.Pending;

    public Guid? CompletedByProfileId { get; private set; }
    public DateTimeOffset? CompletedOnUtc { get; private set; }

    public Guid? DecidedByProfileId { get; private set; }
    public DateTimeOffset? DecidedOnUtc { get; private set; }

    public string? DecisionReason { get; private set; }

    public static ChoreOccurrence Create(
        Guid householdId,
        Guid assignmentId,
        Guid childProfileId,
        string choreName,
        int tokenAmount,
        bool requiresApproval,
        DateTimeOffset dueAtUtc,
        int opensBeforeDueMinutes,
        int closesAfterDueMinutes)
    {
        if (householdId == Guid.Empty)
        {
            throw new ArgumentException("Household id is required.", nameof(householdId));
        }

        if (assignmentId == Guid.Empty)
        {
            throw new ArgumentException("Assignment id is required.", nameof(assignmentId));
        }

        if (childProfileId == Guid.Empty)
        {
            throw new ArgumentException("Child profile id is required.", nameof(childProfileId));
        }

        if (string.IsNullOrWhiteSpace(choreName))
        {
            throw new ArgumentException("Chore name is required.", nameof(choreName));
        }

        var normalizedName = choreName.Trim();
        if (normalizedName.Length > Rules.ChoreNameMaxLength)
        {
            throw new ArgumentException($"Chore name cannot exceed {Rules.ChoreNameMaxLength} characters.", nameof(choreName));
        }

        if (tokenAmount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(tokenAmount), "Token amount cannot be negative.");
        }

        if (opensBeforeDueMinutes < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(opensBeforeDueMinutes), "Opens-before minutes cannot be negative.");
        }

        if (closesAfterDueMinutes < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(closesAfterDueMinutes), "Closes-after minutes cannot be negative.");
        }

        var opensAtUtc = dueAtUtc.AddMinutes(-opensBeforeDueMinutes);
        var closesAtUtc = dueAtUtc.AddMinutes(closesAfterDueMinutes);

        return new ChoreOccurrence
        {
            Id = Guid.CreateVersion7(),
            HouseholdId = householdId,
            AssignmentId = assignmentId,
            ChildProfileId = childProfileId,
            ChoreName = normalizedName,
            TokenAmount = tokenAmount,
            RequiresApproval = requiresApproval,
            DueAtUtc = dueAtUtc,
            OpensAtUtc = opensAtUtc,
            ClosesAtUtc = closesAtUtc,
            Status = ChoreOccurrenceStatus.Pending
        };
    }

    public void MarkCompleted(Guid completedByProfileId, DateTimeOffset nowUtc)
    {
        if (Status != ChoreOccurrenceStatus.Pending)
        {
            throw new InvalidOperationException("Only pending occurrences can be completed.");
        }

        if (completedByProfileId == Guid.Empty)
        {
            throw new ArgumentException("Completed by profile id is required.", nameof(completedByProfileId));
        }

        if (nowUtc < OpensAtUtc)
        {
            throw new InvalidOperationException("Chore cannot be completed before the window opens.");
        }

        if (nowUtc > ClosesAtUtc)
        {
            throw new InvalidOperationException("Chore window has closed.");
        }

        CompletedByProfileId = completedByProfileId;
        CompletedOnUtc = nowUtc;

        if (RequiresApproval)
        {
            Status = ChoreOccurrenceStatus.PendingApproval;
            return;
        }

        ApproveInternal(completedByProfileId, nowUtc, decisionReason: null);
    }

    public void Approve(Guid approvedByProfileId, DateTimeOffset nowUtc, string? decisionReason)
    {
        if (Status != ChoreOccurrenceStatus.PendingApproval)
        {
            throw new InvalidOperationException("Only occurrences pending approval can be approved.");
        }

        if (approvedByProfileId == Guid.Empty)
        {
            throw new ArgumentException("Approved by profile id is required.", nameof(approvedByProfileId));
        }

        ApproveInternal(approvedByProfileId, nowUtc, decisionReason);
    }

    public void Reject(Guid decidedByProfileId, DateTimeOffset nowUtc, string? decisionReason)
    {
        if (Status != ChoreOccurrenceStatus.PendingApproval)
        {
            throw new InvalidOperationException("Only occurrences pending approval can be rejected.");
        }

        if (decidedByProfileId == Guid.Empty)
        {
            throw new ArgumentException("Decided by profile id is required.", nameof(decidedByProfileId));
        }

        Status = ChoreOccurrenceStatus.Rejected;
        DecidedByProfileId = decidedByProfileId;
        DecidedOnUtc = nowUtc;
        DecisionReason = NormalizeDecisionReason(decisionReason);
    }

    private void ApproveInternal(Guid actorProfileId, DateTimeOffset nowUtc, string? decisionReason)
    {
        Status = ChoreOccurrenceStatus.Approved;
        DecidedByProfileId = actorProfileId;
        DecidedOnUtc = nowUtc;
        DecisionReason = NormalizeDecisionReason(decisionReason);

        AddEvent(new ChoreOccurrenceApproved(
            Id,
            HouseholdId,
            ChildProfileId,
            actorProfileId,
            ChoreName,
            TokenAmount,
            nowUtc));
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

    public static class Rules
    {
        public const int ChoreNameMaxLength = 100;
        public const int DecisionReasonMaxLength = 512;
    }
}
