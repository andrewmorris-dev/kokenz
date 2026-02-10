using Kokenz.Web.Modules.Planning.Domain.Events;
using Kokenz.Web.Modules.Planning.Domain.Model;

namespace Kokenz.Test.Unit.Modules.Planning.Domain.Model;

public static class ChoreOccurrenceTests
{
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class MarkCompletedShould
    {
        [Fact]
        public void MoveToPendingApprovalWhenApprovalRequired()
        {
            var occurrence = ChoreOccurrence.Create(
                Guid.CreateVersion7(),
                Guid.CreateVersion7(),
                Guid.CreateVersion7(),
                "Laundry",
                tokenAmount: 5,
                requiresApproval: true,
                dueAtUtc: DateTimeOffset.UtcNow,
                opensBeforeDueMinutes: 60,
                closesAfterDueMinutes: 60);

            var child = Guid.CreateVersion7();
            var now = occurrence.DueAtUtc;

            occurrence.MarkCompleted(child, now);

            occurrence.Status.ShouldBe(ChoreOccurrenceStatus.PendingApproval);
            occurrence.CompletedByProfileId.ShouldBe(child);
            occurrence.CompletedOnUtc.ShouldBe(now);
            occurrence.Events.Count.ShouldBe(0);
        }

        [Fact]
        public void AutoApproveAndRaiseEventWhenApprovalNotRequired()
        {
            var occurrence = ChoreOccurrence.Create(
                Guid.CreateVersion7(),
                Guid.CreateVersion7(),
                Guid.CreateVersion7(),
                "Bed",
                tokenAmount: 1,
                requiresApproval: false,
                dueAtUtc: DateTimeOffset.UtcNow,
                opensBeforeDueMinutes: 0,
                closesAfterDueMinutes: 60);

            var child = Guid.CreateVersion7();
            var now = occurrence.DueAtUtc.AddMinutes(1);

            occurrence.MarkCompleted(child, now);

            occurrence.Status.ShouldBe(ChoreOccurrenceStatus.Approved);
            occurrence.Events.Count.ShouldBe(1);

            var @event = occurrence.Events.Single().ShouldBeOfType<ChoreOccurrenceApproved>();
            @event.OccurrenceId.ShouldBe(occurrence.Id);
            @event.ChildProfileId.ShouldBe(occurrence.ChildProfileId);
            @event.TokenAmount.ShouldBe(occurrence.TokenAmount);
        }
    }

    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class ApproveShould
    {
        [Fact]
        public void ApprovePendingApprovalAndRaiseEvent()
        {
            var occurrence = ChoreOccurrence.Create(
                Guid.CreateVersion7(),
                Guid.CreateVersion7(),
                Guid.CreateVersion7(),
                "Trash",
                tokenAmount: 10,
                requiresApproval: true,
                dueAtUtc: DateTimeOffset.UtcNow,
                opensBeforeDueMinutes: 0,
                closesAfterDueMinutes: 120);

            var child = Guid.CreateVersion7();
            occurrence.MarkCompleted(child, occurrence.DueAtUtc.AddMinutes(1));

            var parent = Guid.CreateVersion7();
            var approvedOn = DateTimeOffset.UtcNow;

            occurrence.Approve(parent, approvedOn, decisionReason: "Looks good");

            occurrence.Status.ShouldBe(ChoreOccurrenceStatus.Approved);
            occurrence.DecidedByProfileId.ShouldBe(parent);
            occurrence.DecidedOnUtc.ShouldBe(approvedOn);
            occurrence.DecisionReason.ShouldBe("Looks good");

            occurrence.Events.Count.ShouldBe(1);
            occurrence.Events.Single().ShouldBeOfType<ChoreOccurrenceApproved>();
        }
    }

    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class RejectShould
    {
        [Fact]
        public void RejectPendingApprovalWithoutRaisingEvent()
        {
            var occurrence = ChoreOccurrence.Create(
                Guid.CreateVersion7(),
                Guid.CreateVersion7(),
                Guid.CreateVersion7(),
                "Trash",
                tokenAmount: 10,
                requiresApproval: true,
                dueAtUtc: DateTimeOffset.UtcNow,
                opensBeforeDueMinutes: 0,
                closesAfterDueMinutes: 120);

            var child = Guid.CreateVersion7();
            occurrence.MarkCompleted(child, occurrence.DueAtUtc.AddMinutes(1));

            var parent = Guid.CreateVersion7();
            var rejectedOn = DateTimeOffset.UtcNow;

            occurrence.Reject(parent, rejectedOn, decisionReason: "Not done");

            occurrence.Status.ShouldBe(ChoreOccurrenceStatus.Rejected);
            occurrence.DecidedByProfileId.ShouldBe(parent);
            occurrence.DecidedOnUtc.ShouldBe(rejectedOn);
            occurrence.DecisionReason.ShouldBe("Not done");

            occurrence.Events.Count.ShouldBe(0);
        }
    }
}

