using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Playwright;
using Nodaly.AutomatedTests.Core;
using Nodaly.AutomatedTests.Models;
using Nodaly.AutomatedTests.Pages;

namespace Nodaly.AutomatedTests.Interactions;

public sealed record ScheduleRow(string Day, TimeOnly? From, TimeOnly? To);
public sealed record DoctorAppointmentRow(string Status, string Record, string Reason);
public sealed record ClinicPatientRow(int Id, string Name, string Email, string Status);
public sealed record PatientFormValues(string FullName, string Email, string Contact, string Birthdate, string Sex, string Address);
public sealed record ActivityRow(string When, string User, string Action, string Record);

/// <summary>Reads the time radios currently offered by the booking picker (value = "HH:mm").</summary>
public static class PickerReader
{
    public static async Task<List<string>> GetOfferedTimeValuesAsync(IPage page)
    {
        var radios = page.Locator("input[type='radio'][name='time']");
        var count = await radios.CountAsync();
        var values = new List<string>();
        for (var i = 0; i < count; i++)
            values.Add(await radios.Nth(i).GetAttributeAsync("value") ?? string.Empty);
        return values;
    }
}

/// <summary>Clinic ▸ Appointment Requests actions: approve, cancel, reschedule.</summary>
public sealed class ClinicRequestActions : InteractionBase
{
    public ClinicRequestActions(IPage page) : base(page) { }

    private ILocator Row(int id) => Page.Locator("table.table tbody tr")
        .Filter(new() { HasTextRegex = new Regex($@"^\s*{id}(?!\d)") });

    public async Task OpenAsync(string? status = null, string? search = null)
    {
        var qs = new List<string>();
        if (!string.IsNullOrWhiteSpace(status)) qs.Add($"status={Uri.EscapeDataString(status)}");
        if (!string.IsNullOrWhiteSpace(search)) qs.Add($"q={Uri.EscapeDataString(search)}");
        await GotoAsync("/Clinic/Requests" + (qs.Count > 0 ? "?" + string.Join("&", qs) : ""));
        await Page.GetByRole(AriaRole.Heading, new() { Name = "Appointment requests", Exact = true }).WaitForAsync();
    }

    public async Task<bool> HasApproveButtonAsync(int id) =>
        await Row(id).GetByRole(AriaRole.Button, new() { Name = "Approve", Exact = true }).CountAsync() > 0;

    public async Task<FlashMessage> ApproveAsync(int id)
    {
        await Page.RunAndWaitForNavigationAsync(() => Row(id).GetByRole(AriaRole.Button, new() { Name = "Approve", Exact = true }).ClickAsync());
        return await WaitForFlashAsync();
    }

    public async Task OpenRescheduleAsync(int id)
    {
        await Row(id).GetByRole(AriaRole.Link, new() { Name = "Reschedule", Exact = true }).ClickAsync();
        await Page.GetByRole(AriaRole.Heading, new() { NameRegex = new Regex($@"^Reschedule appointment #{id}$") }).WaitForAsync();
    }

    public async Task ShowTimesAsync(DateOnly date)
    {
        await Page.Locator("#date").FillAsync(UiFormat.IsoDate(date));
        await Page.GetByRole(AriaRole.Button, new() { Name = "Show available times", Exact = true }).ClickAsync();
        await Page.Locator("h2", new() { HasTextRegex = new Regex(@"^\s*2\.\s*Pick a time on") }).WaitForAsync();
    }

    private ILocator TimeRadio(TimeOnly time) =>
        Page.Locator($"input[type='radio'][name='time'][value='{UiFormat.SlotValue(time)}']");

    public async Task<bool> IsTimeOfferedAsync(TimeOnly time) => await TimeRadio(time).CountAsync() > 0;

    public Task SelectTimeAsync(TimeOnly time) =>
        Page.Locator("label.slot", new() { Has = TimeRadio(time) }).ClickAsync();

    public async Task<FlashMessage> ConfirmNewTimeAsync()
    {
        await Page.RunAndWaitForNavigationAsync(() => Page.GetByRole(AriaRole.Button, new() { Name = "Confirm new time", Exact = true }).ClickAsync());
        return await WaitForFlashAsync();
    }
}

/// <summary>Patient ▸ My Appointments: cancel action that returns the banner.</summary>
public sealed class PatientCancelActions : InteractionBase
{
    public PatientCancelActions(IPage page) : base(page) { }

    public async Task<FlashMessage> CancelFirstActiveAsync()
    {
        await Page.Locator("table.table tbody tr")
            .GetByRole(AriaRole.Button, new() { Name = "Cancel", Exact = true }).First.ClickAsync();
        return await WaitForFlashAsync();
    }
}

/// <summary>Clinic ▸ Doctors &amp; Schedules ▸ weekly availability of one doctor (F-03).</summary>
public sealed class ClinicScheduleManagement : InteractionBase
{
    private readonly ClinicDoctorsPage _doctors;
    private readonly ClinicDoctorSchedulePage _schedule;

    public ClinicScheduleManagement(IPage page) : base(page)
    {
        _doctors = new ClinicDoctorsPage(page);
        _schedule = new ClinicDoctorSchedulePage(page);
    }

    public async Task OpenAsync(string doctorName)
    {
        await GotoAsync(ClinicDoctorsPage.Path);
        await _doctors.Heading.WaitForAsync();
        await _doctors.ScheduleLink(doctorName).First.ClickAsync();
        await _schedule.HeadingFor(doctorName).WaitForAsync();
    }

    public async Task<List<ScheduleRow>> GetRowsAsync()
    {
        var result = new List<ScheduleRow>();
        var rows = _schedule.AvailabilityRows;
        var count = await rows.CountAsync();
        for (var i = 0; i < count; i++)
        {
            var cells = _schedule.Cells(rows.Nth(i));
            var day = ((await cells.Nth(ClinicDoctorSchedulePage.DayColumn).TextContentAsync()) ?? "").Trim();
            var hours = (await cells.Nth(ClinicDoctorSchedulePage.HoursColumn).InnerTextAsync()).Split('–');
            if (hours.Length != 2) throw new InvalidOperationException("Unexpected weekly hours format.");
            var from = UiFormat.ParseTime(hours[0]);
            var to = UiFormat.ParseTime(hours[1]);
            result.Add(new ScheduleRow(day, from, to));
        }
        return result;
    }

    public async Task<FlashMessage> AddAsync(DayOfWeek day, TimeOnly start, TimeOnly end, int? slotMinutes = null)
    {
        await _schedule.ScheduleType.SelectOptionAsync("weekly");
        await _schedule.DaySelect.SelectOptionAsync(day.ToString());
        await _schedule.SlotMinutesInput.FillAsync((slotMinutes ?? Nodaly.AutomatedTests.Config.TestSettings.SlotMinutes).ToString(System.Globalization.CultureInfo.InvariantCulture));
        await _schedule.StartTimeInput.FillAsync(start.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture));
        await _schedule.EndTimeInput.FillAsync(end.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture));
        await Page.RunAndWaitForNavigationAsync(() => _schedule.AddButton.ClickAsync());
        return await WaitForFlashAsync();
    }

    public async Task<FlashMessage> RemoveRowAsync(int index)
    {
        await _schedule.AvailabilityRows.Nth(index)
            .GetByRole(AriaRole.Button, new() { Name = "Remove", Exact = true }).ClickAsync();   // confirm() accepted by page handler
        return await WaitForFlashAsync();
    }

    public async Task RemoveAllOnDayAsync(DayOfWeek day)
    {
        for (var guard = 0; guard < 20; guard++)
        {
            var rows = await GetRowsAsync();
            var index = rows.FindIndex(r => string.Equals(r.Day, day.ToString(), StringComparison.OrdinalIgnoreCase));
            if (index < 0) return;
            var flash = await RemoveRowAsync(index);
            if (flash.IsError) throw new InvalidOperationException(flash.Text);
        }
    }
}

/// <summary>Doctor ▸ My appointments and Consultation record (F-04).</summary>
public sealed class DoctorConsultationActions : InteractionBase
{
    public DoctorConsultationActions(IPage page) : base(page) { }

    private ILocator Row(string patientName) =>
        Page.Locator("table.table tbody tr", new() { HasText = patientName });

    public async Task OpenAppointmentsAsync(string? status = null)
    {
        await GotoAsync(string.IsNullOrWhiteSpace(status) ? "/Doctor/Appointments" : $"/Doctor/Appointments?status={Uri.EscapeDataString(status)}");
        await Page.GetByRole(AriaRole.Heading, new() { Name = "My appointments", Exact = true }).WaitForAsync();
    }

    public async Task<DoctorAppointmentRow> GetRowAsync(string patientName)
    {
        var cells = Row(patientName).First.Locator("td");
        var reason = ((await cells.Nth(2).TextContentAsync()) ?? "").Trim();
        var status = ((await cells.Nth(3).Locator(".badge").TextContentAsync()) ?? "").Trim();
        var record = ((await cells.Nth(4).TextContentAsync()) ?? "").Trim();
        return new DoctorAppointmentRow(status, record, reason);
    }

    /// <summary>Clicks "Write record" or "Open record" in the patient's row.</summary>
    public async Task OpenRecordAsync(string patientName)
    {
        await Row(patientName).First.GetByRole(AriaRole.Link, new() { NameRegex = new Regex("^(Write|Open) record$") }).ClickAsync();
        await Page.GetByRole(AriaRole.Heading, new() { Name = "Consultation record", Exact = true }).WaitForAsync();
    }

    public Task<string> GetSubtitleAsync() => Page.Locator(".page-head p").First.InnerTextAsync();

    public async Task FillRecordAsync(DateOnly date, string diagnosis, string notes)
    {
        await Page.Locator("#consultationDate").FillAsync(UiFormat.IsoDate(date));
        await Page.Locator("#diagnosis").FillAsync(diagnosis);
        await Page.Locator("#treatmentNotes").FillAsync(notes);
    }

    public async Task<FlashMessage> SaveRecordAsync()
    {
        await Page.RunAndWaitForNavigationAsync(() => Page.GetByRole(AriaRole.Button, new() { Name = "Save record", Exact = true }).ClickAsync());
        return await WaitForFlashAsync();   // success banner after redirect, or the error alert on the same page
    }

    /// <summary>Open the appointment's record form, fill it and save.</summary>
    public async Task<FlashMessage> WriteRecordAsync(string patientName, DateOnly date, string diagnosis, string notes)
    {
        await OpenAppointmentsAsync();
        await OpenRecordAsync(patientName);
        await FillRecordAsync(date, diagnosis, notes);
        return await SaveRecordAsync();
    }

    public Task<string> GetDateAsync() => Page.Locator("#consultationDate").InputValueAsync();
    public Task<string> GetDiagnosisAsync() => Page.Locator("#diagnosis").InputValueAsync();
    public Task<string> GetNotesAsync() => Page.Locator("#treatmentNotes").InputValueAsync();

    public Task<bool> IsCompleteButtonEnabledAsync() =>
        Page.GetByRole(AriaRole.Button, new() { Name = "Mark as completed", Exact = true }).IsEnabledAsync();

    /// <summary>Submits the existing Complete form with form.requestSubmit() (the button is disabled without a record).</summary>
    public async Task<FlashMessage> ClickCompleteAsync()
    {
        await Page.RunAndWaitForNavigationAsync(() => Page.GetByRole(AriaRole.Button, new() { Name = "Mark as completed", Exact = true }).ClickAsync());
        return await WaitForFlashAsync();
    }

    public async Task<FlashMessage> SubmitCompleteFormAsync()
    {
        await Page.RunAndWaitForNavigationAsync(async () => await Page.Locator("form[action*='/Complete']").EvaluateAsync("f => f.requestSubmit()"));
        return await WaitForFlashAsync();
    }
}

/// <summary>Patient ▸ My consultation records (read-only).</summary>
public sealed class PatientRecordsActions : InteractionBase
{
    public PatientRecordsActions(IPage page) : base(page) { }

    public async Task OpenAsync()
    {
        await GotoAsync("/Patient/Records");
        await Page.GetByRole(AriaRole.Heading, new() { Name = "My consultation records", Exact = true }).WaitForAsync();
    }

    public Task<IReadOnlyList<string>> GetRecordTextsAsync() => Page.Locator(".record").AllInnerTextsAsync();

    public async Task<string> GetEmptyNoticeAsync() =>
        await Page.Locator(".empty").CountAsync() == 0 ? string.Empty : (await Page.Locator(".empty").First.InnerTextAsync()).Trim();

    public Task<string> GetPageTextAsync() => Page.Locator("body").InnerTextAsync();
}

/// <summary>Clinic ▸ Patients (add, search, edit) – F-05.</summary>
public sealed class ClinicPatientActions : InteractionBase
{
    public ClinicPatientActions(IPage page) : base(page) { }

    public async Task OpenAsync(string? search = null)
    {
        await GotoAsync(string.IsNullOrWhiteSpace(search) ? "/Clinic/Patients" : $"/Clinic/Patients?q={Uri.EscapeDataString(search)}");
        await Page.GetByRole(AriaRole.Heading, new() { Name = "Patients", Exact = true }).WaitForAsync();
    }

    public async Task<List<ClinicPatientRow>> GetRowsAsync()
    {
        var result = new List<ClinicPatientRow>();
        var rows = Page.Locator("table.table tbody tr");
        var count = await rows.CountAsync();
        for (var i = 0; i < count; i++)
        {
            var cells = rows.Nth(i).Locator("td");
            _ = int.TryParse(((await cells.Nth(0).TextContentAsync()) ?? "").Trim().TrimStart('#'), out var id);
            var lines = await LinesAsync(cells.Nth(1));
            var status = ((await cells.Nth(5).TextContentAsync()) ?? "").Trim();
            result.Add(new ClinicPatientRow(id, lines.ElementAtOrDefault(0) ?? "", lines.ElementAtOrDefault(1) ?? "", status));
        }
        return result;
    }

    public async Task OpenAddFormAsync()
    {
        await GotoAsync("/Clinic/PatientCreate");
        await Page.GetByRole(AriaRole.Heading, new() { Name = "Add patient", Exact = true }).WaitForAsync();
    }

    public async Task FillAddFormAsync(PatientAccount p)
    {
        await Page.Locator("#fullName").FillAsync(p.FullName);
        await Page.Locator("#email").FillAsync(p.Email);
        await Page.Locator("#contactNumber").FillAsync(p.ContactNumber);
        await Page.Locator("#birthdate").FillAsync(UiFormat.IsoDate(p.Birthdate));
        await Page.Locator("#sex").SelectOptionAsync(p.Sex);
        await Page.Locator("#address").FillAsync(p.Address);
        await Page.Locator("#password").FillAsync(p.Password);
    }

    public async Task<FlashMessage> SubmitAddAsync()
    {
        await Page.RunAndWaitForNavigationAsync(() => Page.GetByRole(AriaRole.Button, new() { Name = "Add patient", Exact = true }).ClickAsync());
        return await WaitForFlashAsync();
    }

    public async Task OpenEditAsync(int patientId)
    {
        await Page.Locator("table.table tbody tr")
            .Filter(new() { HasTextRegex = new Regex($@"^\s*#{patientId}(?!\d)") })
            .GetByRole(AriaRole.Link, new() { Name = "Edit", Exact = true }).ClickAsync();
        await Page.GetByRole(AriaRole.Heading, new() { Name = "Edit patient", Exact = true }).WaitForAsync();
    }

    public async Task<PatientFormValues> GetEditValuesAsync() => new(
        await Page.Locator("#fullName").InputValueAsync(),
        await Page.Locator("#email").InputValueAsync(),
        await Page.Locator("#contactNumber").InputValueAsync(),
        await Page.Locator("#birthdate").InputValueAsync(),
        await Page.Locator("#sex").InputValueAsync(),
        await Page.Locator("#address").InputValueAsync());

    public async Task<FlashMessage> SaveEditAsync(string fullName, string contact, string address)
    {
        await Page.Locator("#fullName").FillAsync(fullName);
        await Page.Locator("#contactNumber").FillAsync(contact);
        await Page.Locator("#address").FillAsync(address);
        await Page.RunAndWaitForNavigationAsync(() => Page.GetByRole(AriaRole.Button, new() { Name = "Save changes", Exact = true }).ClickAsync());
        return await WaitForFlashAsync();
    }
}

/// <summary>Admin ▸ Activity log (search by action or actor email).</summary>
public sealed class AdminActivityLogActions : InteractionBase
{
    public AdminActivityLogActions(IPage page) : base(page) { }

    public async Task OpenAsync(string? search = null)
    {
        await GotoAsync(string.IsNullOrWhiteSpace(search) ? "/Admin/ActivityLog" : $"/Admin/ActivityLog?q={Uri.EscapeDataString(search)}");
        await Page.GetByRole(AriaRole.Heading, new() { Name = "Activity log", Exact = true }).WaitForAsync();
    }

    public async Task<List<ActivityRow>> GetRowsAsync()
    {
        var result = new List<ActivityRow>();
        var rows = Page.Locator("table.table tbody tr");
        var count = await rows.CountAsync();
        for (var i = 0; i < count; i++)
        {
            var cells = rows.Nth(i).Locator("td");
            string T(string? s) => (s ?? "").Trim();
            result.Add(new ActivityRow(
                T(await cells.Nth(0).TextContentAsync()), T(await cells.Nth(1).TextContentAsync()),
                T(await cells.Nth(2).TextContentAsync()), T(await cells.Nth(3).TextContentAsync())));
        }
        return result;
    }

    public Task<string> GetPageTextAsync() => Page.Locator("body").InnerTextAsync();

    public async Task SearchAsync(string text)
    {
        await Page.Locator("input[name='q']").FillAsync(text);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Search", Exact = true }).ClickAsync();
        await Page.GetByRole(AriaRole.Heading, new() { Name = "Activity log", Exact = true }).WaitForAsync();
    }

    public async Task ResetAsync()
    {
        await Page.GetByRole(AriaRole.Link, new() { Name = "Reset", Exact = true }).ClickAsync();
        await Page.GetByRole(AriaRole.Heading, new() { Name = "Activity log", Exact = true }).WaitForAsync();
    }

    public Task<string> GetHeaderTextAsync() => Page.Locator(".page-head p").First.InnerTextAsync();   // "... N entries."

    public async Task<string> GetEmptyNoticeAsync() =>
        await Page.Locator(".empty").CountAsync() == 0 ? string.Empty : (await Page.Locator(".empty").First.InnerTextAsync()).Trim();

    public async Task<string> GetPagerTextAsync() =>
        (await Page.Locator(".pager span").First.InnerTextAsync()).Trim();                              // "Page 1 of 2"

    public Task<bool> HasNextAsync() => Page.GetByRole(AriaRole.Link, new() { Name = "Next", Exact = true }).IsVisibleAsync();

    public async Task ClickNextAsync()
    {
        await Page.GetByRole(AriaRole.Link, new() { Name = "Next", Exact = true }).ClickAsync();
        await Page.Locator(".pager").WaitForAsync();
    }

    public async Task ClickPreviousAsync()
    {
        await Page.GetByRole(AriaRole.Link, new() { Name = "Previous", Exact = true }).ClickAsync();
        await Page.Locator(".pager").WaitForAsync();
    }
}