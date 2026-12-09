using Microsoft.Playwright;

namespace Nodaly.AutomatedTests.Pages;

/// <summary>Views/Clinic/Requests.cshtml (nav label "Appointment Requests").</summary>
public sealed class ClinicRequestsPage
{
    public const string Path = "/Clinic/Requests";

    // Column order: # | Date & time | Patient | Doctor | Reason | Status | (actions)
    public const int IdColumn = 0;
    public const int DateTimeColumn = 1;
    public const int PatientColumn = 2;
    public const int DoctorColumn = 3;
    public const int ReasonColumn = 4;
    public const int StatusColumn = 5;
    public const int ActionsColumn = 6;

    private readonly IPage _page;

    public ClinicRequestsPage(IPage page) => _page = page;

    public ILocator Heading => _page.GetByRole(AriaRole.Heading, new() { Name = "Appointment requests", Exact = true });
    public ILocator Rows => _page.Locator("table.table tbody tr");
    public ILocator Cells(ILocator row) => row.Locator("td");
    public ILocator TimeInDateCell(ILocator row) => Cells(row).Nth(DateTimeColumn).Locator(".muted");
    public ILocator StatusBadge(ILocator row) => Cells(row).Nth(StatusColumn).Locator(".badge");
    public ILocator ApproveButton(ILocator row) => row.GetByRole(AriaRole.Button, new() { Name = "Approve", Exact = true });
    public ILocator CancelButton(ILocator row) => row.GetByRole(AriaRole.Button, new() { Name = "Cancel", Exact = true });
}
