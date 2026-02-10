using Kokenz.Web.Platform.Core.Domain.Common;

namespace Kokenz.Web.Modules.Planning.Domain.Model;

/// <summary>
/// Represents a scheduled chore assigned to a single child within a household.
/// </summary>
/// <remarks>
/// Each assignment produces recurring occurrences. For scenarios like alternating weeks between children, model that as
/// two assignments with different start dates and a weekly interval (ex: interval=2, offset start by 1 week).
/// </remarks>
public sealed class ChoreAssignment : EntityWithAuditAndStatus<Guid>
{
    public Guid HouseholdId { get; private set; }
    public Guid ChildProfileId { get; private set; }
    public Guid CreatedByProfileId { get; private set; }

    public string Name { get; private set; } = string.Empty;
    public int TokenAmount { get; private set; }

    /// <summary>
    /// Whether this chore requires parent approval after the child marks it complete.
    /// </summary>
    public bool RequiresApproval { get; private set; }

    public ChoreRecurrenceUnit RecurrenceUnit { get; private set; }
    public int RecurrenceInterval { get; private set; }
    public ChoreWeekdays Weekdays { get; private set; }

    /// <summary>
    /// The due date/time for the first occurrence (UTC).
    /// </summary>
    public DateTimeOffset FirstDueAtUtc { get; private set; }

    /// <summary>
    /// How many minutes before due the occurrence window opens.
    /// </summary>
    public int OpensBeforeDueMinutes { get; private set; }

    /// <summary>
    /// How many minutes after due the occurrence window closes (late allowance).
    /// </summary>
    public int ClosesAfterDueMinutes { get; private set; }

    /// <summary>
    /// Optional schedule end boundary (UTC). When set, occurrences after this time are not generated.
    /// </summary>
    public DateTimeOffset? EndsOnUtc { get; private set; }

    public static ChoreAssignment Create(
        Guid householdId,
        Guid childProfileId,
        Guid createdByProfileId,
        string name,
        int tokenAmount,
        bool requiresApproval,
        ChoreRecurrenceUnit recurrenceUnit,
        int recurrenceInterval,
        ChoreWeekdays weekdays,
        DateTimeOffset firstDueAtUtc,
        int opensBeforeDueMinutes,
        int closesAfterDueMinutes,
        DateTimeOffset? endsOnUtc)
    {
        if (householdId == Guid.Empty)
        {
            throw new ArgumentException("Household id is required.", nameof(householdId));
        }

        if (childProfileId == Guid.Empty)
        {
            throw new ArgumentException("Child profile id is required.", nameof(childProfileId));
        }

        if (createdByProfileId == Guid.Empty)
        {
            throw new ArgumentException("Created by profile id is required.", nameof(createdByProfileId));
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Chore name is required.", nameof(name));
        }

        var trimmedName = name.Trim();
        if (trimmedName.Length > Rules.NameMaxLength)
        {
            throw new ArgumentException($"Chore name cannot exceed {Rules.NameMaxLength} characters.", nameof(name));
        }

        if (tokenAmount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(tokenAmount), "Token amount cannot be negative.");
        }

        if (recurrenceInterval <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(recurrenceInterval), "Recurrence interval must be greater than 0.");
        }

        if (opensBeforeDueMinutes < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(opensBeforeDueMinutes), "Opens-before minutes cannot be negative.");
        }

        if (closesAfterDueMinutes < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(closesAfterDueMinutes), "Closes-after minutes cannot be negative.");
        }

        if (endsOnUtc is not null && endsOnUtc < firstDueAtUtc)
        {
            throw new ArgumentException("Ends-on must be greater than or equal to the first due date.", nameof(endsOnUtc));
        }

        // Default weekday selection for weekly chores when none provided: use the first due day.
        if (recurrenceUnit == ChoreRecurrenceUnit.Weekly && weekdays == ChoreWeekdays.None)
        {
            weekdays = MapDayOfWeek(firstDueAtUtc.DayOfWeek);
        }

        return new ChoreAssignment
        {
            Id = Guid.CreateVersion7(),
            HouseholdId = householdId,
            ChildProfileId = childProfileId,
            CreatedByProfileId = createdByProfileId,
            Name = trimmedName,
            TokenAmount = tokenAmount,
            RequiresApproval = requiresApproval,
            RecurrenceUnit = recurrenceUnit,
            RecurrenceInterval = recurrenceInterval,
            Weekdays = weekdays,
            FirstDueAtUtc = firstDueAtUtc,
            OpensBeforeDueMinutes = opensBeforeDueMinutes,
            ClosesAfterDueMinutes = closesAfterDueMinutes,
            EndsOnUtc = endsOnUtc
        };
    }

    public IEnumerable<DateTimeOffset> EnumerateDueTimesUtc(DateTimeOffset rangeStartUtc, DateTimeOffset rangeEndUtc)
    {
        if (rangeEndUtc < rangeStartUtc)
        {
            yield break;
        }

        var cappedEnd = EndsOnUtc is not null && EndsOnUtc < rangeEndUtc
            ? EndsOnUtc.Value
            : rangeEndUtc;

        if (cappedEnd < FirstDueAtUtc)
        {
            yield break;
        }

        var start = rangeStartUtc < FirstDueAtUtc ? FirstDueAtUtc : rangeStartUtc;

        switch (RecurrenceUnit)
        {
            case ChoreRecurrenceUnit.Daily:
                foreach (var due in EnumerateDaily(start, cappedEnd))
                {
                    yield return due;
                }
                yield break;
            case ChoreRecurrenceUnit.Weekly:
                foreach (var due in EnumerateWeekly(start, cappedEnd))
                {
                    yield return due;
                }
                yield break;
            default:
                throw new InvalidOperationException($"Unsupported recurrence unit '{RecurrenceUnit}'.");
        }
    }

    private IEnumerable<DateTimeOffset> EnumerateDaily(DateTimeOffset startUtc, DateTimeOffset endUtc)
    {
        var intervalDays = RecurrenceInterval;

        var due = FirstDueAtUtc;
        if (due < startUtc)
        {
            var deltaDays = (startUtc - due).TotalDays;
            var steps = (int)Math.Floor(deltaDays / intervalDays);
            due = due.AddDays(steps * intervalDays);
            while (due < startUtc)
            {
                due = due.AddDays(intervalDays);
            }
        }

        while (due <= endUtc)
        {
            yield return due;
            due = due.AddDays(intervalDays);
        }
    }

    private IEnumerable<DateTimeOffset> EnumerateWeekly(DateTimeOffset startUtc, DateTimeOffset endUtc)
    {
        var intervalWeeks = RecurrenceInterval;
        var dueTime = FirstDueAtUtc.TimeOfDay;

        var firstWeekStart = GetWeekStart(FirstDueAtUtc.Date);

        // Iterate by day over the requested window (small horizon), then filter by weekly rule.
        for (var date = startUtc.Date; date <= endUtc.Date; date = date.AddDays(1))
        {
            var dayMask = MapDayOfWeek(date.DayOfWeek);
            if (dayMask == ChoreWeekdays.None || (Weekdays & dayMask) == 0)
            {
                continue;
            }

            var candidateWeekStart = GetWeekStart(date);
            var weekIndex = (int)((candidateWeekStart - firstWeekStart).TotalDays / 7);
            if (weekIndex < 0 || (weekIndex % intervalWeeks) != 0)
            {
                continue;
            }

            var candidateDue = new DateTimeOffset(date.Add(dueTime), TimeSpan.Zero);
            if (candidateDue < FirstDueAtUtc)
            {
                continue;
            }

            if (candidateDue < startUtc || candidateDue > endUtc)
            {
                continue;
            }

            yield return candidateDue;
        }
    }

    private static DateTime GetWeekStart(DateTime dateUtc)
    {
        // ISO-ish week start (Monday).
        var dayOfWeek = dateUtc.DayOfWeek;
        var offset = dayOfWeek switch
        {
            DayOfWeek.Monday => 0,
            DayOfWeek.Tuesday => 1,
            DayOfWeek.Wednesday => 2,
            DayOfWeek.Thursday => 3,
            DayOfWeek.Friday => 4,
            DayOfWeek.Saturday => 5,
            DayOfWeek.Sunday => 6,
            _ => 0
        };

        return dateUtc.AddDays(-offset);
    }

    private static ChoreWeekdays MapDayOfWeek(DayOfWeek dayOfWeek) =>
        dayOfWeek switch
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

    public static class Rules
    {
        public const int NameMaxLength = 100;
    }
}

