using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Playwright;
using Nodaly.AutomatedTests.Core;
using Nodaly.AutomatedTests.Models;
using Nodaly.AutomatedTests.Pages;

namespace Nodaly.AutomatedTests.Interactions;

/// <summary>Patient ▸ My Appointments: reading the list and cancelling appointments.</summary>
public sealed class PatientAppointmentsInteractions : InteractionBase
{
    private readonly PatientAppointmentsPage _view;

    public PatientAppointmentsInteractions(IPage page) : base(page) => _view = new PatientAppointmentsPage(page);

    public async Task OpenAsync()
    {
        await GotoAsync(PatientAppointmentsPage.Path);
        await _view.Heading.WaitForAsync();
    }

    public async Task<IReadOnlyList<PatientAppointmentRow>> GetRowsAsync()
    {
        await _view.Heading.WaitForAsync();
        var result = new List<PatientAppointmentRow>();
        var rows = _view.Rows;
        var count = await rows.CountAsync();

        for (var i = 0; i < count; i++)
        {
            var row = rows.Nth(i);
            var cells = _view.Cells(row);

            var dateText = (await LinesAsync(cells.Nth(PatientAppointmentsPage.DateTimeColumn)))[0];
            var timeText = (await _view.TimeInDateCell(row).TextContentAsync())?.Trim() ?? string.Empty;
            var doctor = await FirstLineAsync(cells.Nth(PatientAppointmentsPage.DoctorColumn));
            var clinic = ((await cells.Nth(PatientAppointmentsPage.ClinicColumn).TextContentAsync()) ?? string.Empty).Trim();
            // Reason is read with TextContent and NOT trimmed so an exact 500-character comparison is possible.
            var reason = (await cells.Nth(PatientAppointmentsPage.ReasonColumn).TextContentAsync()) ?? string.Empty;
            var status = ((await _view.StatusBadge(row).TextContentAsync()) ?? string.Empty).Trim();

            result.Add(new PatientAppointmentRow(
                UiFormat.ParseDate(dateText), UiFormat.ParseTime(timeText), dateText, timeText,
                doctor, clinic, reason, status));
        }

        return result;
    }

    /// <summary>Cancels every Pending/Approved appointment of the signed-in patient (frees the slots again).</summary>
    public async Task CancelAllActiveAsync()
    {
        await OpenAsync();
        for (var guard = 0; guard < 20 && await _view.CancelButtons.CountAsync() > 0; guard++)
        {
            await _view.CancelButtons.First.ClickAsync();   // the confirm() dialog is accepted by the page handler
            await WaitForFlashAsync();
        }
    }
}
