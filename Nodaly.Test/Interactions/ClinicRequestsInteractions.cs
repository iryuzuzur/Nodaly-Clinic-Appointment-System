using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Playwright;
using Nodaly.AutomatedTests.Core;
using Nodaly.AutomatedTests.Models;
using Nodaly.AutomatedTests.Pages;

namespace Nodaly.AutomatedTests.Interactions;

/// <summary>Clinic ▸ Appointment Requests: reading the list and cancelling appointments.</summary>
public sealed class ClinicRequestsInteractions : InteractionBase
{
    private readonly ClinicRequestsPage _view;

    public ClinicRequestsInteractions(IPage page) : base(page) => _view = new ClinicRequestsPage(page);

    /// <summary>Opens the list, optionally filtered with the page's own search (patient or doctor name).</summary>
    public async Task OpenAsync(string? search = null)
    {
        var url = string.IsNullOrWhiteSpace(search)
            ? ClinicRequestsPage.Path
            : $"{ClinicRequestsPage.Path}?q={Uri.EscapeDataString(search)}";
        await GotoAsync(url);
        await _view.Heading.WaitForAsync();
    }

    public async Task<IReadOnlyList<ClinicAppointmentRow>> GetRowsAsync()
    {
        await _view.Heading.WaitForAsync();
        var result = new List<ClinicAppointmentRow>();
        var rows = _view.Rows;
        var count = await rows.CountAsync();

        for (var i = 0; i < count; i++)
        {
            var row = rows.Nth(i);
            var cells = _view.Cells(row);

            _ = int.TryParse((await cells.Nth(ClinicRequestsPage.IdColumn).TextContentAsync())?.Trim(), out var id);
            var dateText = (await LinesAsync(cells.Nth(ClinicRequestsPage.DateTimeColumn)))[0];
            var timeText = (await _view.TimeInDateCell(row).TextContentAsync())?.Trim() ?? string.Empty;
            var patient = await FirstLineAsync(cells.Nth(ClinicRequestsPage.PatientColumn));
            var doctor = ((await cells.Nth(ClinicRequestsPage.DoctorColumn).TextContentAsync()) ?? string.Empty).Trim();
            var reason = (await cells.Nth(ClinicRequestsPage.ReasonColumn).TextContentAsync()) ?? string.Empty;
            var status = ((await _view.StatusBadge(row).TextContentAsync()) ?? string.Empty).Trim();
            var hasApprove = await _view.ApproveButton(row).CountAsync() > 0;

            result.Add(new ClinicAppointmentRow(
                id, UiFormat.ParseDate(dateText), UiFormat.ParseTime(timeText),
                patient, doctor, reason, status, hasApprove));
        }

        return result;
    }

    /// <summary>
    /// Fixture clean-up: cancels every Pending/Approved appointment of the doctor on the date.
    /// Returns how many were cancelled.
    /// </summary>
    public async Task<int> CancelActiveAppointmentsAsync(string doctorName, DateOnly date)
    {
        var cancelled = 0;
        for (var guard = 0; guard < 50; guard++)
        {
            await OpenAsync(doctorName);

            var candidates = _view.Rows
                .Filter(new() { HasText = UiFormat.Date(date) })
                .Filter(new() { HasText = doctorName })
                .Filter(new() { Has = Page.GetByRole(AriaRole.Button, new() { Name = "Cancel", Exact = true }) });

            if (await candidates.CountAsync() == 0) break;

            await _view.CancelButton(candidates.First).ClickAsync();   // confirm() accepted by the page handler
            await WaitForFlashAsync();
            cancelled++;
        }

        return cancelled;
    }
}
