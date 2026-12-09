using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Playwright;
using Nodaly.AutomatedTests.Models;
using Nodaly.AutomatedTests.Pages;

namespace Nodaly.AutomatedTests.Interactions;

/// <summary>Shared plumbing for all interaction classes: navigation, flash banners, cell reading.</summary>
public abstract class InteractionBase
{
    protected IPage Page { get; }
    protected DashboardShellPage Shell { get; }

    protected InteractionBase(IPage page)
    {
        Page = page;
        Shell = new DashboardShellPage(page);
    }

    protected async Task GotoAsync(string pathAndQuery) => await Page.GotoAsync(pathAndQuery);

    public async Task ReloadAsync() => await Page.ReloadAsync();

    /// <summary>
    /// Waits for the success/error banner that every POST-redirect-GET in the application produces
    /// (TempData Success/Error) and returns it.
    /// </summary>
    public async Task<FlashMessage> WaitForFlashAsync()
    {
        await Shell.AnyFlash.First.WaitForAsync();
        var isError = await Shell.ErrorFlash.CountAsync() > 0;
        var text = await (isError ? Shell.ErrorFlash : Shell.SuccessFlash).First.TextContentAsync();
        return new FlashMessage(isError, (text ?? string.Empty).Trim());
    }

    /// <summary>Visible text of a table cell split into trimmed, non-empty lines (block children start a new line).</summary>
    protected static async Task<string[]> LinesAsync(ILocator cell)
    {
        var text = await cell.InnerTextAsync();
        return text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    protected static async Task<string> FirstLineAsync(ILocator cell) =>
        (await LinesAsync(cell)).FirstOrDefault() ?? string.Empty;
}
