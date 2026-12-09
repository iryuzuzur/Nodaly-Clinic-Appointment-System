using System;
using System.Threading.Tasks;
using Microsoft.Playwright;
using Nodaly.AutomatedTests.Config;
using NUnit.Framework;

// IMPORTANT: this namespace is the ROOT namespace of the test project on purpose.
// NUnit applies a [SetUpFixture] to every test in its namespace and all child namespaces,
// so this one browser is shared by F-01 now and by F-02, F-03... later without any change here.
namespace Nodaly.AutomatedTests;

[SetUpFixture]
public class BrowserSetup
{
    private static IPlaywright? _playwright;
    private static IBrowser? _browser;

    public static IBrowser Browser =>
        _browser ?? throw new InvalidOperationException("The browser has not been started yet (BrowserSetup.OneTimeSetUp).");

    [OneTimeSetUp]
    public async Task StartBrowserAsync()
    {
        // The browser configuration provided for the project, unchanged. The 'using' declarations of the
        // original snippet are replaced by the OneTimeTearDown below so the browser lives for the whole run.
        _playwright = await Playwright.CreateAsync();
        _browser = await _playwright.Chromium.LaunchAsync(
            new BrowserTypeLaunchOptions
            {
                Headless = false,
                Channel = "msedge",
                SlowMo = 500
            }
        );
    }

    [OneTimeTearDown]
    public async Task StopBrowserAsync()
    {
        if (_browser != null) await _browser.DisposeAsync();
        _playwright?.Dispose();
        _browser = null;
        _playwright = null;
    }

    /// <summary>A fresh, isolated browser context (own cookies = own signed-in role).</summary>
    public static Task<IBrowserContext> NewContextAsync() =>
        Browser.NewContextAsync(new BrowserNewContextOptions
        {
            BaseURL = TestSettings.BaseUrl,   // lets Pages use relative paths such as "/Patient/Appointments"
            IgnoreHTTPSErrors = true          // the ASP.NET Core development certificate
        });

    /// <summary>New page that automatically accepts confirm() dialogs (e.g. "Cancel this appointment?").</summary>
    public static async Task<IPage> NewPageAsync(IBrowserContext context)
    {
        var page = await context.NewPageAsync();
        page.Dialog += async (_, dialog) => await dialog.AcceptAsync();
        return page;
    }
}
