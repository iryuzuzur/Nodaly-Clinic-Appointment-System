using Microsoft.Playwright;

namespace Nodaly.AutomatedTests.Pages;

/// <summary>Views/Shared/_DashboardLayout.cshtml – sidebar, user panel and flash banners of every signed-in page.</summary>
public sealed class DashboardShellPage
{
    private readonly IPage _page;

    public DashboardShellPage(IPage page) => _page = page;

    // <div class="msg msg-ok" role="status"> / <div class="msg msg-err" role="alert">
    public ILocator SuccessFlash => _page.Locator(".msg.msg-ok");
    public ILocator ErrorFlash => _page.Locator(".msg.msg-err");
    public ILocator AnyFlash => SuccessFlash.Or(ErrorFlash);

    public ILocator UserPanel => _page.Locator(".side-user");
    public ILocator LogOutButton => _page.GetByRole(AriaRole.Button, new() { Name = "Log out", Exact = true });

    public ILocator NavLink(string label) =>
        _page.Locator(".side-nav").GetByRole(AriaRole.Link, new() { Name = label, Exact = true });
}
