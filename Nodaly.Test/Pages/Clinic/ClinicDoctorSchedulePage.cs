using Microsoft.Playwright;

namespace Nodaly.AutomatedTests.Pages;

/// <summary>Views/Clinic/Schedule.cshtml – used here only to prepare Doctor A's availability fixture.</summary>
public sealed class ClinicDoctorSchedulePage
{
    // Column order of "Current availability": Day | From | To | (remove)
    public const int DayColumn = 0;
    public const int FromColumn = 1;
    public const int ToColumn = 2;

    private readonly IPage _page;

    public ClinicDoctorSchedulePage(IPage page) => _page = page;

    public ILocator HeadingFor(string doctorName) =>
        _page.Locator("h1", new() { HasText = doctorName });

    public ILocator AvailabilityRows => _page.Locator("table.table tbody tr");
    public ILocator Cells(ILocator row) => row.Locator("td");

    public ILocator DaySelect => _page.Locator("#day");
    public ILocator StartTimeInput => _page.Locator("#startTime");
    public ILocator EndTimeInput => _page.Locator("#endTime");
    public ILocator AddButton => _page.GetByRole(AriaRole.Button, new() { Name = "Add", Exact = true });
}
