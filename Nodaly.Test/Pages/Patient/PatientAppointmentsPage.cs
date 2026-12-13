using Microsoft.Playwright;

namespace Nodaly.AutomatedTests.Pages;

/// <summary>Views/Patient/Appointments.cshtml (nav label "My Appointments").</summary>
public sealed class PatientAppointmentsPage
{
    public const string Path = "/Patient/Appointments";

    // Column order of the table: Date & time | Doctor | Clinic | Reason | Status | (actions)
    public const int DateTimeColumn = 0;
    public const int DoctorColumn = 1;
    public const int ClinicColumn = 2;
    public const int ReasonColumn = 3;
    public const int StatusColumn = 4;

    private readonly IPage _page;

    public PatientAppointmentsPage(IPage page) => _page = page;

    public ILocator Heading => _page.GetByRole(AriaRole.Heading, new() { Name = "My appointments", Exact = true });
    public ILocator Rows => _page.Locator("table.table tbody tr");
    public ILocator Cells(ILocator row) => row.Locator("td");
    public ILocator TimeInDateCell(ILocator row) => Cells(row).Nth(DateTimeColumn).Locator(".muted");
    public ILocator StatusBadge(ILocator row) => Cells(row).Nth(StatusColumn).Locator(".badge");
    public ILocator CancelButtons => Rows.GetByRole(AriaRole.Button, new() { Name = "Cancel", Exact = true });
}
