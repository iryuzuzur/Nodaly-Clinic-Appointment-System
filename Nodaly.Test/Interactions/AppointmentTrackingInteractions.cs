using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Playwright;
using Nodaly.AutomatedTests.Core;

namespace Nodaly.AutomatedTests.Interactions;

public sealed record AdminAppointmentRow(int Id, string Patient, string Doctor, string Clinic, string Reason, string Status);
public sealed record DoctorHistoryRow(DateOnly? Date, TimeOnly? Time, string Patient, string Reason, string Status, string Record);
public sealed record DoctorBookedRow(DateOnly? Date, TimeOnly? Time, string Patient, string Status);

internal static class CellText
{
    public static string Clean(string? s) => (s ?? string.Empty).Trim();
}

/// <summary>The All / Pending / Approved / Completed / Cancelled tabs (Views/Shared/_StatusTabs.cshtml).</summary>
public static class StatusTabs
{
    public static async Task SelectAsync(IPage page, string? status)
    {
        var label = string.IsNullOrWhiteSpace(status) ? "All" : status;
        var exact = new Regex($@"^\s*{Regex.Escape(label)}\s*$");
        await page.Locator(".tabs a.tab", new() { HasTextRegex = exact }).ClickAsync();
        await page.Locator(".tabs a.tab.on", new() { HasTextRegex = exact }).WaitForAsync();   // new page is showing
    }
}

/// <summary>Admin ▸ Appointments (read-only list of every appointment).</summary>
public sealed class AdminAppointmentsActions : InteractionBase
{
    public AdminAppointmentsActions(IPage page) : base(page) { }

    private ILocator Heading => Page.GetByRole(AriaRole.Heading, new() { Name = "Appointments", Exact = true });

    public async Task OpenAsync()
    {
        await GotoAsync("/Admin/Appointments");
        await Heading.WaitForAsync();
    }

    public async Task SelectTabAsync(string? status)
    {
        await StatusTabs.SelectAsync(Page, status);
        await Heading.WaitForAsync();
    }

    // Column order: # | Date & time | Patient | Doctor | Clinic | Reason | Status
    public async Task<List<AdminAppointmentRow>> GetRowsAsync()
    {
        await Heading.WaitForAsync();
        var result = new List<AdminAppointmentRow>();
        var rows = Page.Locator("table.table tbody tr");
        var count = await rows.CountAsync();
        for (var i = 0; i < count; i++)
        {
            var row = rows.Nth(i);
            var cells = row.Locator("td");
            _ = int.TryParse(CellText.Clean(await cells.Nth(0).TextContentAsync()), NumberStyles.Integer, CultureInfo.InvariantCulture, out var id);
            result.Add(new AdminAppointmentRow(
                id,
                CellText.Clean(await cells.Nth(2).TextContentAsync()),
                CellText.Clean(await cells.Nth(3).TextContentAsync()),
                CellText.Clean(await cells.Nth(4).TextContentAsync()),
                CellText.Clean(await cells.Nth(5).TextContentAsync()),
                CellText.Clean(await row.Locator(".badge").First.TextContentAsync())));
        }
        return result;
    }
}

/// <summary>Clinic ▸ Appointment requests: status tabs and the "Search patient or doctor" box (rows are read with ClinicRequestsInteractions).</summary>
public sealed class ClinicRequestSearchActions : InteractionBase
{
    public ClinicRequestSearchActions(IPage page) : base(page) { }

    private ILocator Heading => Page.GetByRole(AriaRole.Heading, new() { Name = "Appointment requests", Exact = true });

    public async Task SelectTabAsync(string? status)
    {
        await StatusTabs.SelectAsync(Page, status);
        await Heading.WaitForAsync();
    }

    public async Task SearchAsync(string text)
    {
        await Page.Locator("input[name='q']").FillAsync(text);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Search", Exact = true }).ClickAsync();
        await Page.WaitForURLAsync(new Regex($@"[?&]q={Regex.Escape(text.Replace(' ', '+'))}(&|$)"));   // the GET form encodes spaces as '+'
        await Heading.WaitForAsync();
    }

    public async Task<string> GetEmptyNoticeAsync() =>
        await Page.Locator(".empty").CountAsync() == 0 ? string.Empty : (await Page.Locator(".empty").First.InnerTextAsync()).Trim();
}

/// <summary>Doctor ▸ My appointments (own history with status tabs).</summary>
public sealed class DoctorAppointmentsActions : InteractionBase
{
    public DoctorAppointmentsActions(IPage page) : base(page) { }

    private ILocator Heading => Page.GetByRole(AriaRole.Heading, new() { Name = "My appointments", Exact = true });

    public async Task OpenAsync()
    {
        await GotoAsync("/Doctor/Appointments");
        await Heading.WaitForAsync();
    }

    public async Task SelectTabAsync(string? status)
    {
        await StatusTabs.SelectAsync(Page, status);
        await Heading.WaitForAsync();
    }

    // Column order: Date & time | Patient | Reason | Status | Record | (actions)
    public async Task<List<DoctorHistoryRow>> GetRowsAsync()
    {
        await Heading.WaitForAsync();
        var result = new List<DoctorHistoryRow>();
        var rows = Page.Locator("table.table tbody tr");
        var count = await rows.CountAsync();
        for (var i = 0; i < count; i++)
        {
            var row = rows.Nth(i);
            var cells = row.Locator("td");
            var dateLines = await LinesAsync(cells.Nth(0));
            var time = CellText.Clean(await cells.Nth(0).Locator(".muted").TextContentAsync());
            result.Add(new DoctorHistoryRow(
                UiFormat.ParseDate(dateLines.Length > 0 ? dateLines[0] : null),
                UiFormat.ParseTime(time),
                await FirstLineAsync(cells.Nth(1)),
                CellText.Clean(await cells.Nth(2).TextContentAsync()),
                CellText.Clean(await row.Locator(".badge").First.TextContentAsync()),
                CellText.Clean(await cells.Nth(4).TextContentAsync())));
        }
        return result;
    }
}

/// <summary>Doctor ▸ My schedule ▸ "Booked from today".</summary>
public sealed class DoctorScheduleActions : InteractionBase
{
    public DoctorScheduleActions(IPage page) : base(page) { }

    private ILocator Heading => Page.GetByRole(AriaRole.Heading, new() { Name = "My schedule", Exact = true });

    private ILocator BookedPanel => Page.Locator("section.panel",
        new() { Has = Page.GetByRole(AriaRole.Heading, new() { Name = "Booked from today", Exact = true }) });

    public async Task OpenAsync()
    {
        await GotoAsync("/Doctor/Schedule");
        await Heading.WaitForAsync();
    }

    // Column order: When (date + time) | Patient | Status
    public async Task<List<DoctorBookedRow>> GetBookedAsync()
    {
        await Heading.WaitForAsync();
        var result = new List<DoctorBookedRow>();
        var rows = BookedPanel.Locator("table.table tbody tr");
        var count = await rows.CountAsync();
        for (var i = 0; i < count; i++)
        {
            var row = rows.Nth(i);
            var cells = row.Locator("td");
            var dateLines = await LinesAsync(cells.Nth(0));
            var time = CellText.Clean(await cells.Nth(0).Locator(".muted").TextContentAsync());
            result.Add(new DoctorBookedRow(
                UiFormat.ParseDate(dateLines.Length > 0 ? dateLines[0] : null),
                UiFormat.ParseTime(time),
                CellText.Clean(await cells.Nth(1).TextContentAsync()),
                CellText.Clean(await row.Locator(".badge").First.TextContentAsync())));
        }
        return result;
    }
}

/// <summary>Doctor ▸ Dashboard statistic tiles (Today, Records to write, Pending, Completed, Patients seen).</summary>
public sealed class DoctorDashboardActions : InteractionBase
{
    public DoctorDashboardActions(IPage page) : base(page) { }

    public async Task OpenAsync()
    {
        await GotoAsync("/Doctor/Dashboard");
        await Page.Locator(".stats .stat").First.WaitForAsync();
    }

    public async Task<Dictionary<string, int>> ReadStatsAsync()
    {
        await Page.Locator(".stats .stat").First.WaitForAsync();
        var result = new Dictionary<string, int>();
        var tiles = Page.Locator(".stats .stat");
        var count = await tiles.CountAsync();
        for (var i = 0; i < count; i++)
        {
            var label = CellText.Clean(await tiles.Nth(i).Locator(".label").TextContentAsync());
            var ok = int.TryParse(CellText.Clean(await tiles.Nth(i).Locator(".value").TextContentAsync()),
                NumberStyles.Integer, CultureInfo.InvariantCulture, out var value);
            result[label] = ok ? value : -1;
        }
        return result;
    }
}