using System;
using System.Threading.Tasks;
using Microsoft.Playwright;
using Nodaly.AutomatedTests.Models;
using System.Text.RegularExpressions;

namespace Nodaly.AutomatedTests.Interactions;

// new class
public sealed class AdminUserActions : InteractionBase
{
    public AdminUserActions(IPage page) : base(page) { }

    private ILocator Row(string email) =>
        Page.Locator("table.table tbody tr").Filter(new() { HasText = email });

    public async Task OpenAsync(string email) =>
        await GotoAsync($"/Admin/Users?q={Uri.EscapeDataString(email)}");

    /// <summary>"Active" or "Inactive" (first badge of the Status cell).</summary>
    public async Task<string> GetStatusAsync(string email) =>
        ((await Row(email).Locator("td").Nth(4).Locator(".badge").First.TextContentAsync()) ?? "").Trim();

    public async Task<FlashMessage> DeactivateAsync(string email)
    {
        await OpenAsync(email);
        await Page.RunAndWaitForNavigationAsync(() => Row(email).GetByRole(AriaRole.Button, new() { Name = "Deactivate", Exact = true }).ClickAsync());
        return await WaitForFlashAsync();
    }

    public async Task<FlashMessage> ActivateAsync(string email)
    {
        await OpenAsync(email);
        await Page.RunAndWaitForNavigationAsync(() => Row(email).GetByRole(AriaRole.Button, new() { Name = "Activate", Exact = true }).ClickAsync());
        return await WaitForFlashAsync();
    }
}
