using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Playwright;
using Nodaly.AutomatedTests.Core;
using Nodaly.AutomatedTests.Pages;

namespace Nodaly.AutomatedTests.Interactions;

/// <summary>
/// Clinic ▸ Doctors &amp; Schedules. Used ONLY to prepare the common fixture "Doctor A has availability"
/// (the seed script in SQL/dbsetup.md creates the doctor but no weekly schedule). This is not F-03 testing.
/// </summary>
public sealed class ClinicScheduleInteractions : InteractionBase
{
    private readonly ClinicDoctorsPage _doctors;
    private readonly ClinicDoctorSchedulePage _schedule;

    public ClinicScheduleInteractions(IPage page) : base(page)
    {
        _doctors = new ClinicDoctorsPage(page);
        _schedule = new ClinicDoctorSchedulePage(page);
    }

    /// <summary>
    /// Makes sure the doctor has a weekly window on <paramref name="day"/> that yields slots covering
    /// [coverFrom, coverTo). Adds <paramref name="coverFrom"/>–<paramref name="addUntil"/> when the day has no window.
    /// Existing, non-matching windows are never changed or removed – the method fails instead.
    /// </summary>
    public async Task EnsureWeeklyAvailabilityAsync(
        string doctorName, DayOfWeek day, TimeOnly coverFrom, TimeOnly coverTo, int slotMinutes, TimeOnly addUntil)
    {
        await GotoAsync(ClinicDoctorsPage.Path);
        await _doctors.Heading.WaitForAsync();
        if (await _doctors.DoctorRow(doctorName).CountAsync() == 0)
            throw new InvalidOperationException($"Doctor '{doctorName}' is not listed under the clinic.");

        await _doctors.ScheduleLink(doctorName).First.ClickAsync();
        await _schedule.HeadingFor(doctorName).WaitForAsync();

        var windows = await ReadWindowsAsync(day);

        var covered = windows.Any(w =>
            w.From <= coverFrom && w.To >= coverTo &&
            (coverFrom.ToTimeSpan() - w.From.ToTimeSpan()).TotalMinutes % slotMinutes == 0);
        if (covered) return;

        if (windows.Count > 0)
            throw new InvalidOperationException(
                $"{doctorName} already has {day} availability that does not provide the {coverFrom:HH:mm}/{coverTo:HH:mm} slots " +
                "needed by the F-01 tests. Adjust that schedule manually (or use another doctor via the DoctorAName setting).");

        await _schedule.DaySelect.SelectOptionAsync(day.ToString());
        await _schedule.StartTimeInput.FillAsync(coverFrom.ToString("HH:mm", CultureInfo.InvariantCulture));
        await _schedule.EndTimeInput.FillAsync(addUntil.ToString("HH:mm", CultureInfo.InvariantCulture));
        await _schedule.AddButton.ClickAsync();

        var flash = await WaitForFlashAsync();
        if (flash.IsError)
            throw new InvalidOperationException($"Could not add the availability fixture: {flash.Text}");
    }

    private async Task<List<(TimeOnly From, TimeOnly To)>> ReadWindowsAsync(DayOfWeek day)
    {
        var windows = new List<(TimeOnly, TimeOnly)>();
        var rows = _schedule.AvailabilityRows;
        var count = await rows.CountAsync();

        for (var i = 0; i < count; i++)
        {
            var cells = _schedule.Cells(rows.Nth(i));
            var dayText = ((await cells.Nth(ClinicDoctorSchedulePage.DayColumn).TextContentAsync()) ?? "").Trim();
            if (!string.Equals(dayText, day.ToString(), StringComparison.OrdinalIgnoreCase)) continue;

            var fromText = ((await cells.Nth(ClinicDoctorSchedulePage.FromColumn).TextContentAsync()) ?? "").Trim();
            var toText = ((await cells.Nth(ClinicDoctorSchedulePage.ToColumn).TextContentAsync()) ?? "").Trim();
            var start = UiFormat.ParseTime(fromText);
            var end = UiFormat.ParseTime(toText);
            if (start is null || end is null)
                throw new InvalidOperationException(
                    $"Could not read the availability times '{fromText}'–'{toText}'. Set the UiCulture setting to the application's culture.");

            windows.Add((start.Value, end.Value));
        }

        return windows;
    }
}
