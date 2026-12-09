using System;

namespace Nodaly.AutomatedTests.TestData;

/// <summary>Common fixture dates from the Test Plan (section 8), calculated in local time.</summary>
public static class ScheduleDates
{
    /// <summary>"Date A": the next future Monday (never today). Fixed once per run so midnight cannot move it.</summary>
    public static readonly DateOnly DateA = NextMonday(DateOnly.FromDateTime(DateTime.Now));

    public static DateOnly NextMonday(DateOnly from)
    {
        var daysAhead = ((int)DayOfWeek.Monday - (int)from.DayOfWeek + 7) % 7;
        return from.AddDays(daysAhead == 0 ? 7 : daysAhead);
    }
}
