using Microsoft.Playwright;

namespace Nodaly.AutomatedTests.Pages;

/// <summary>Views/Clinic/Schedule.cshtml – used here only to prepare Doctor A's availability fixture.</summary>
public sealed class ClinicDoctorSchedulePage
{
    // Column order of "Weekly availability": Day | Hours | Slot | Applies | Status | actions
    public const int DayColumn = 0;
    public const int HoursColumn = 1;
    public const int SlotColumn = 2;
    public const int AppliesColumn = 3;
    public const int StatusColumn = 4;

    private readonly IPage _page;

    public ClinicDoctorSchedulePage(IPage page) => _page = page;

    public ILocator HeadingFor(string doctorName) =>
        _page.Locator("h1", new() { HasText = doctorName });

    public ILocator AvailabilityRows => _page.Locator("section.panel", new() { Has = _page.GetByRole(AriaRole.Heading, new() { Name = "Weekly availability", Exact = true }) }).Locator("table.table tbody tr");
    public ILocator Cells(ILocator row) => row.Locator("td");

    public ILocator DaySelect => _page.Locator("#day");
    public ILocator StartTimeInput => _page.Locator("#startTime");
    public ILocator EndTimeInput => _page.Locator("#endTime");
    public ILocator SlotMinutesInput => _page.Locator("#slotMinutes");
    public ILocator ScheduleType => _page.Locator("#scheduleType");
    public ILocator AddButton => _page.GetByRole(AriaRole.Button, new() { Name = "Add", Exact = true });
}
