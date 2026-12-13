using System;
using System.Globalization;
using Nodaly.AutomatedTests.Config;

namespace Nodaly.AutomatedTests.Core;

/// <summary>Mirrors Helpers/UiHelper.cs of the application (Date = "MMM d, yyyy", Time = "h:mm tt").</summary>
public static class UiFormat
{
    private static CultureInfo Culture => TestSettings.UiCulture;

    public static string Date(DateOnly date) => date.ToString("MMM d, yyyy", Culture);

    public static string Time(TimeOnly time) => time.ToString("h:mm tt", Culture);

    /// <summary>Value attribute of the slot radio buttons (_BookingPicker.cshtml uses "HH:mm").</summary>
    public static string SlotValue(TimeOnly time) => time.ToString("HH:mm", CultureInfo.InvariantCulture);

    public static string IsoDate(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    public static DateOnly? ParseDate(string? text) =>
        DateOnly.TryParseExact((text ?? "").Trim(), "MMM d, yyyy", Culture, DateTimeStyles.None, out var d) ? d : null;

    public static TimeOnly? ParseTime(string? text) =>
        TimeOnly.TryParse((text ?? "").Trim(), Culture, DateTimeStyles.None, out var t) ? t : null;
}
