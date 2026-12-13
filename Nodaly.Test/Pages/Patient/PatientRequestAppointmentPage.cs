using Microsoft.Playwright;

namespace Nodaly.AutomatedTests.Pages;

/// <summary>Views/Patient/RequestAppointment.cshtml – a heading plus the shared booking picker.</summary>
public sealed class PatientRequestAppointmentPage
{
    public const string Path = "/Patient/RequestAppointment";

    private readonly IPage _page;

    public PatientRequestAppointmentPage(IPage page)
    {
        _page = page;
        Picker = new BookingPickerPage(page);
    }

    public BookingPickerPage Picker { get; }

    public ILocator Heading => _page.GetByRole(AriaRole.Heading, new() { Name = "Request an appointment", Exact = true });
}
