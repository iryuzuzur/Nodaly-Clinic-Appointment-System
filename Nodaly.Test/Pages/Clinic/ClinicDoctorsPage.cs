using Microsoft.Playwright;

namespace Nodaly.AutomatedTests.Pages;

/// <summary>Views/Clinic/Doctors.cshtml (nav label "Doctors &amp; Schedules").</summary>
public sealed class ClinicDoctorsPage
{
    public const string Path = "/Clinic/Doctors";

    private readonly IPage _page;

    public ClinicDoctorsPage(IPage page) => _page = page;

    public ILocator Heading => _page.GetByRole(AriaRole.Heading, new() { Name = "Doctors & schedules", Exact = true });
    public ILocator DoctorRow(string doctorName) =>
        _page.Locator("table.table tbody tr", new() { HasText = doctorName });
    public ILocator ScheduleLink(string doctorName) =>
        DoctorRow(doctorName).GetByRole(AriaRole.Link, new() { Name = "Schedule", Exact = true });
}
