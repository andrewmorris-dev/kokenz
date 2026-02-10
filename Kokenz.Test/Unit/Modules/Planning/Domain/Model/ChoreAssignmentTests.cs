using Kokenz.Web.Modules.Planning.Domain.Model;

namespace Kokenz.Test.Unit.Modules.Planning.Domain.Model;

public static class ChoreAssignmentTests
{
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class EnumerateDueTimesUtcShould
    {
        [Fact]
        public void ReturnDailyDueTimesForInterval1()
        {
            var assignment = ChoreAssignment.Create(
                Guid.CreateVersion7(),
                Guid.CreateVersion7(),
                Guid.CreateVersion7(),
                "Bed",
                tokenAmount: 5,
                requiresApproval: false,
                recurrenceUnit: ChoreRecurrenceUnit.Daily,
                recurrenceInterval: 1,
                weekdays: ChoreWeekdays.None,
                firstDueAtUtc: new DateTimeOffset(2026, 2, 1, 12, 0, 0, TimeSpan.Zero),
                opensBeforeDueMinutes: 0,
                closesAfterDueMinutes: 0,
                endsOnUtc: null);

            var rangeStart = new DateTimeOffset(2026, 2, 1, 0, 0, 0, TimeSpan.Zero);
            var rangeEnd = new DateTimeOffset(2026, 2, 3, 23, 59, 59, TimeSpan.Zero);

            var due = assignment.EnumerateDueTimesUtc(rangeStart, rangeEnd).ToList();

            due.Count.ShouldBe(3);
            due[0].ShouldBe(new DateTimeOffset(2026, 2, 1, 12, 0, 0, TimeSpan.Zero));
            due[1].ShouldBe(new DateTimeOffset(2026, 2, 2, 12, 0, 0, TimeSpan.Zero));
            due[2].ShouldBe(new DateTimeOffset(2026, 2, 3, 12, 0, 0, TimeSpan.Zero));
        }

        [Fact]
        public void ReturnDailyDueTimesForInterval2()
        {
            var assignment = ChoreAssignment.Create(
                Guid.CreateVersion7(),
                Guid.CreateVersion7(),
                Guid.CreateVersion7(),
                "Trash",
                tokenAmount: 10,
                requiresApproval: true,
                recurrenceUnit: ChoreRecurrenceUnit.Daily,
                recurrenceInterval: 2,
                weekdays: ChoreWeekdays.None,
                firstDueAtUtc: new DateTimeOffset(2026, 2, 1, 7, 0, 0, TimeSpan.Zero),
                opensBeforeDueMinutes: 0,
                closesAfterDueMinutes: 0,
                endsOnUtc: null);

            var rangeStart = new DateTimeOffset(2026, 2, 1, 0, 0, 0, TimeSpan.Zero);
            var rangeEnd = new DateTimeOffset(2026, 2, 8, 0, 0, 0, TimeSpan.Zero);

            var due = assignment.EnumerateDueTimesUtc(rangeStart, rangeEnd).ToList();

            due.Count.ShouldBe(4);
            due[0].ShouldBe(new DateTimeOffset(2026, 2, 1, 7, 0, 0, TimeSpan.Zero));
            due[1].ShouldBe(new DateTimeOffset(2026, 2, 3, 7, 0, 0, TimeSpan.Zero));
            due[2].ShouldBe(new DateTimeOffset(2026, 2, 5, 7, 0, 0, TimeSpan.Zero));
            due[3].ShouldBe(new DateTimeOffset(2026, 2, 7, 7, 0, 0, TimeSpan.Zero));
        }

        [Fact]
        public void ReturnWeeklyDueTimesForInterval2OnSelectedWeekday()
        {
            // Choose an arbitrary day, then move forward to a Wednesday for determinism.
            var firstDue = new DateTimeOffset(2026, 2, 1, 8, 0, 0, TimeSpan.Zero);
            while (firstDue.DayOfWeek != DayOfWeek.Wednesday)
            {
                firstDue = firstDue.AddDays(1);
            }

            var assignment = ChoreAssignment.Create(
                Guid.CreateVersion7(),
                Guid.CreateVersion7(),
                Guid.CreateVersion7(),
                "Trash (Alt Week)",
                tokenAmount: 10,
                requiresApproval: true,
                recurrenceUnit: ChoreRecurrenceUnit.Weekly,
                recurrenceInterval: 2,
                weekdays: ChoreWeekdays.Wednesday,
                firstDueAtUtc: firstDue,
                opensBeforeDueMinutes: 0,
                closesAfterDueMinutes: 0,
                endsOnUtc: null);

            var rangeStart = firstDue.AddDays(-1);
            var rangeEnd = firstDue.AddDays(20);

            var due = assignment.EnumerateDueTimesUtc(rangeStart, rangeEnd).ToList();

            due.Count.ShouldBe(2);
            due[0].ShouldBe(firstDue);
            due[1].ShouldBe(firstDue.AddDays(14));
        }

        [Fact]
        public void DefaultWeekdaysToFirstDueWhenWeeklyAndNoneProvided()
        {
            var firstDue = new DateTimeOffset(2026, 2, 1, 8, 0, 0, TimeSpan.Zero);
            var expected = firstDue.DayOfWeek switch
            {
                DayOfWeek.Monday => ChoreWeekdays.Monday,
                DayOfWeek.Tuesday => ChoreWeekdays.Tuesday,
                DayOfWeek.Wednesday => ChoreWeekdays.Wednesday,
                DayOfWeek.Thursday => ChoreWeekdays.Thursday,
                DayOfWeek.Friday => ChoreWeekdays.Friday,
                DayOfWeek.Saturday => ChoreWeekdays.Saturday,
                DayOfWeek.Sunday => ChoreWeekdays.Sunday,
                _ => ChoreWeekdays.None
            };

            var assignment = ChoreAssignment.Create(
                Guid.CreateVersion7(),
                Guid.CreateVersion7(),
                Guid.CreateVersion7(),
                "Weekly",
                tokenAmount: 1,
                requiresApproval: true,
                recurrenceUnit: ChoreRecurrenceUnit.Weekly,
                recurrenceInterval: 1,
                weekdays: ChoreWeekdays.None,
                firstDueAtUtc: firstDue,
                opensBeforeDueMinutes: 0,
                closesAfterDueMinutes: 0,
                endsOnUtc: null);

            assignment.Weekdays.ShouldBe(expected);
        }
    }
}
