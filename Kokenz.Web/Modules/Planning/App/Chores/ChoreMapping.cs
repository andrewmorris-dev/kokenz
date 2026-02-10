using Kokenz.Web.Modules.Planning.Domain.Model;
using Kokenz.Web.Shared.Planning.Chores;

namespace Kokenz.Web.Modules.Planning.App.Chores;

internal static class ChoreMapping
{
    public static ChoreRecurrenceUnit ParseRecurrenceUnit(string? value)
    {
        if (string.Equals(value, ChoreRecurrenceUnitValues.Daily, StringComparison.OrdinalIgnoreCase))
        {
            return ChoreRecurrenceUnit.Daily;
        }

        if (string.Equals(value, ChoreRecurrenceUnitValues.Weekly, StringComparison.OrdinalIgnoreCase))
        {
            return ChoreRecurrenceUnit.Weekly;
        }

        throw new ArgumentException("Unsupported recurrence unit.", nameof(value));
    }

    public static string ToRecurrenceUnitValue(ChoreRecurrenceUnit unit)
        => unit switch
        {
            ChoreRecurrenceUnit.Daily => ChoreRecurrenceUnitValues.Daily,
            ChoreRecurrenceUnit.Weekly => ChoreRecurrenceUnitValues.Weekly,
            _ => unit.ToString()
        };

    public static ChoreWeekdays ParseWeekdays(IReadOnlyList<string>? weekdays)
    {
        if (weekdays is null || weekdays.Count == 0)
        {
            return ChoreWeekdays.None;
        }

        var mask = ChoreWeekdays.None;

        foreach (var item in weekdays)
        {
            if (string.IsNullOrWhiteSpace(item))
            {
                continue;
            }

            var normalized = item.Trim();

            mask |= normalized.ToLowerInvariant() switch
            {
                "monday" => ChoreWeekdays.Monday,
                "tuesday" => ChoreWeekdays.Tuesday,
                "wednesday" => ChoreWeekdays.Wednesday,
                "thursday" => ChoreWeekdays.Thursday,
                "friday" => ChoreWeekdays.Friday,
                "saturday" => ChoreWeekdays.Saturday,
                "sunday" => ChoreWeekdays.Sunday,
                _ => throw new ArgumentException($"Unsupported weekday '{normalized}'.", nameof(weekdays))
            };
        }

        return mask;
    }

    public static IReadOnlyList<string> ToWeekdayValues(ChoreWeekdays weekdays)
    {
        if (weekdays == ChoreWeekdays.None)
        {
            return Array.Empty<string>();
        }

        var items = new List<string>(7);

        if ((weekdays & ChoreWeekdays.Monday) != 0) items.Add("monday");
        if ((weekdays & ChoreWeekdays.Tuesday) != 0) items.Add("tuesday");
        if ((weekdays & ChoreWeekdays.Wednesday) != 0) items.Add("wednesday");
        if ((weekdays & ChoreWeekdays.Thursday) != 0) items.Add("thursday");
        if ((weekdays & ChoreWeekdays.Friday) != 0) items.Add("friday");
        if ((weekdays & ChoreWeekdays.Saturday) != 0) items.Add("saturday");
        if ((weekdays & ChoreWeekdays.Sunday) != 0) items.Add("sunday");

        return items;
    }

    public static string ToStatusValue(ChoreOccurrenceStatus status)
        => status switch
        {
            ChoreOccurrenceStatus.Pending => ChoreOccurrenceStatusValues.Pending,
            ChoreOccurrenceStatus.PendingApproval => ChoreOccurrenceStatusValues.PendingApproval,
            ChoreOccurrenceStatus.Approved => ChoreOccurrenceStatusValues.Approved,
            ChoreOccurrenceStatus.Rejected => ChoreOccurrenceStatusValues.Rejected,
            ChoreOccurrenceStatus.Missed => ChoreOccurrenceStatusValues.Missed,
            _ => status.ToString()
        };
}

