using Microsoft.Playwright;

namespace Nodaly.AutomatedTests.Pages;

/// <summary>Views/Nodaly/SignInView.cshtml</summary>
public sealed class SignInPage
{
    public const string Path = "/Nodaly/SignInView";

    private readonly IPage _page;

    public SignInPage(IPage page) => _page = page;

    public ILocator EmailInput => _page.Locator("#email");
    public ILocator PasswordInput => _page.Locator("#password");
    public ILocator SubmitButton => _page.GetByRole(AriaRole.Button, new() { Name = "Sign in", Exact = true });

    public ILocator ErrorAlert => _page.Locator(".auth-alert");        // role="alert"
    public ILocator SuccessAlert => _page.Locator(".auth-success");    // e.g. "Account created. You can now sign in."
}
