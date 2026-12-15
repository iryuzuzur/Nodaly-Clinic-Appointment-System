using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace Nodaly.AutomatedTests.Pages;

/// <summary>
/// Views/Shared/_BookingPicker.cshtml – the partial used by BOTH Patient/RequestAppointment and Clinic/Book.
/// Step 1 (GET form): doctor + date. Step 2 (POST form): time radio, reason, optional "approve now".
/// </summary>
public sealed class BookingPickerPage
{
    private readonly IPage _page;

    public BookingPickerPage(IPage page) => _page = page;

    // ---- Step 1: choose doctor and date ----
    public ILocator DoctorSelect => _page.Locator("#doctorId");
    public ILocator ShowScheduleButton => _page.GetByRole(AriaRole.Button, new() { Name = "Show schedule", Exact = true });
    public ILocator DateInput => _page.Locator("#date");
    public ILocator ShowTimesButton => _page.GetByRole(AriaRole.Button, new() { Name = "Show available times", Exact = true });

    // Option text is "<FullName> · <Specialization> · <ClinicName>" (U+00B7 between the parts).
    public ILocator DoctorOption(string doctorName) =>
        DoctorSelect.Locator("option", new() { HasTextRegex = new Regex($@"^\s*{Regex.Escape(doctorName)}\s*\u00B7") });

    // Walk-in only. Option text is "<FullName> (#<id>)".
    public ILocator PatientSelect => _page.Locator("#patientId");
    public ILocator PatientOption(string fullName) =>
        PatientSelect.Locator("option", new() { HasTextRegex = new Regex($@"^\s*{Regex.Escape(fullName)}\s*\(#\d+\)") });

    // ---- Step 2: choose a time, give a reason ----
    public ILocator TimesHeading => _page.Locator("h2", new() { HasTextRegex = new Regex(@"^\s*\d+\.\s*Pick a time on") });
    public ILocator NoOpenTimesNotice => _page.Locator(".empty", new() { HasText = "No open times" });

    /// <summary>Radio input. The value is "HH:mm" (culture independent). It is visually hidden (opacity 0).</summary>
    public ILocator TimeRadio(string hhmm) => _page.Locator($"input[type='radio'][name='time'][value='{hhmm}']");

    /// <summary>The clickable label around the radio (the radio itself has pointer-events: none).</summary>
    public ILocator TimeOption(string hhmm) => _page.Locator("label.slot", new() { Has = TimeRadio(hhmm) });

    public ILocator ReasonInput => _page.Locator("#reason");
    public ILocator ApproveNowCheckbox => _page.Locator("input[name='approveNow']");

    public ILocator SubmitRequestButton => _page.GetByRole(AriaRole.Button, new() { Name = "Submit request", Exact = true });
    public ILocator BookAppointmentButton => _page.GetByRole(AriaRole.Button, new() { Name = "Book appointment", Exact = true });
}
