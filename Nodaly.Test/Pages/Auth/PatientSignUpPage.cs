using Microsoft.Playwright;

namespace Nodaly.AutomatedTests.Pages;

/// <summary>Views/Nodaly/SignUp Forms/SignUpPatientView.cshtml (route: Nodaly/SignUpPatient)</summary>
public sealed class PatientSignUpPage
{
    public const string Path = "/Nodaly/SignUpPatient";

    private readonly IPage _page;

    public PatientSignUpPage(IPage page) => _page = page;

    public ILocator FullNameInput => _page.Locator("#fullName");
    public ILocator EmailInput => _page.Locator("#email");
    public ILocator ContactNumberInput => _page.Locator("#contactNumber");
    public ILocator PasswordInput => _page.Locator("#password");
    public ILocator ConfirmPasswordInput => _page.Locator("#confirmPassword");
    public ILocator BirthdateInput => _page.Locator("#birthdate");
    public ILocator SexSelect => _page.Locator("#sex");
    public ILocator AddressInput => _page.Locator("#address");
    public ILocator SubmitButton => _page.GetByRole(AriaRole.Button, new() { Name = "Create Patient Account", Exact = true });

    public ILocator ErrorAlert => _page.Locator(".alert.alert-danger");
}
