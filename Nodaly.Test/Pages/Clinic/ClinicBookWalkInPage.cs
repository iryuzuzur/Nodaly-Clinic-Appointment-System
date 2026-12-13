using Microsoft.Playwright;

namespace Nodaly.AutomatedTests.Pages;

/// <summary>Views/Clinic/Book.cshtml (nav label "Book Walk-in") – patient finder plus the shared booking picker.</summary>
public sealed class ClinicBookWalkInPage
{
    public const string Path = "/Clinic/Book";

    private readonly IPage _page;

    public ClinicBookWalkInPage(IPage page)
    {
        _page = page;
        Picker = new BookingPickerPage(page);
    }

    public BookingPickerPage Picker { get; }

    public ILocator Heading => _page.GetByRole(AriaRole.Heading, new() { Name = "Book a walk-in", Exact = true });

    // "Other patient: ID or email" finder (only patients with an earlier booking at the clinic are listed by default)
    public ILocator FindPatientInput => _page.Locator("input[name='find']");
    public ILocator FindPatientButton => _page.GetByRole(AriaRole.Button, new() { Name = "Find patient", Exact = true });
}
