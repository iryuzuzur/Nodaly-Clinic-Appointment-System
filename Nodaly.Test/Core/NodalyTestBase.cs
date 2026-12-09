using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Playwright;
using Nodaly.AutomatedTests.Config;
using Nodaly.AutomatedTests.Interactions;
using Nodaly.AutomatedTests.Models;
using Nodaly.AutomatedTests.TestData;
using NUnit.Framework;
using NUnit.Framework.Interfaces;

namespace Nodaly.AutomatedTests.Core;

/// <summary>A freshly registered, signed-in patient and the page of their own browser context.</summary>
public sealed record PatientSession(PatientAccount Account, IPage Page);

/// <summary>
/// Base class of every feature test class (F-01, later F-02 …). It owns the per-test browser contexts
/// (one per role, so sessions never mix), failure screenshots and the clean-up that keeps tests independent.
/// </summary>
public abstract class NodalyTestBase
{
    private readonly List<IBrowserContext> _contexts = new();
    private readonly List<IPage> _pages = new();
    private readonly List<Func<Task>> _cleanups = new();

    protected static string DoctorA => TestSettings.DoctorAName;
    protected static DateOnly DateA => ScheduleDates.DateA;

    [OneTimeSetUp]
    public Task PrepareCommonFixturesAsync() => TestEnvironment.EnsurePreparedAsync();

    /// <summary>New isolated browser context + page (own cookies).</summary>
    protected async Task<IPage> NewPageAsync()
    {
        var context = await BrowserSetup.NewContextAsync();
        _contexts.Add(context);
        var page = await BrowserSetup.NewPageAsync(context);
        _pages.Add(page);
        return page;
    }

    /// <summary>Registers a new fictional patient through the UI, signs in and schedules appointment clean-up.</summary>
    protected async Task<PatientSession> CreatePatientSessionAsync(string label)
    {
        var account = AccountFactory.CreatePatient(label);
        var page = await NewPageAsync();
        var auth = new AuthInteractions(page);
        await auth.RegisterPatientAsync(account);
        await auth.SignInAsync(account.Email, account.Password);
        CancelAppointmentsOnTeardown(account);
        return new PatientSession(account, page);
    }

    /// <summary>Signs in as "Clinic A" in its own browser context.</summary>
    protected async Task<IPage> CreateClinicSessionAsync()
    {
        var page = await NewPageAsync();
        await new AuthInteractions(page).SignInAsync(TestSettings.ClinicA);
        return page;
    }

    /// <summary>
    /// Registers a teardown step that signs in as the patient and cancels every Pending/Approved appointment,
    /// which frees the slots for the next test (only Pending/Approved appointments occupy a slot).
    /// </summary>
    protected void CancelAppointmentsOnTeardown(PatientAccount patient) =>
        OnTeardown(async () =>
        {
            await using var context = await BrowserSetup.NewContextAsync();
            var page = await BrowserSetup.NewPageAsync(context);
            await new AuthInteractions(page).SignInAsync(patient.Email, patient.Password);
            await new PatientAppointmentsInteractions(page).CancelAllActiveAsync();
        });

    protected void OnTeardown(Func<Task> cleanup) => _cleanups.Add(cleanup);

    [TearDown]
    public async Task BaseTearDownAsync()
    {
        if (TestContext.CurrentContext.Result.Outcome.Status == TestStatus.Failed)
            await AttachScreenshotsAsync();

        for (var i = _cleanups.Count - 1; i >= 0; i--)
        {
            try { await _cleanups[i](); }
            catch (Exception ex)
            {
                // Clean-up problems must not hide the real test result.
                TestContext.Out.WriteLine($"[teardown warning] {ex.Message}");
            }
        }

        foreach (var context in _contexts)
        {
            try { await context.CloseAsync(); } catch { /* already closed */ }
        }

        _cleanups.Clear();
        _contexts.Clear();
        _pages.Clear();
    }

    private async Task AttachScreenshotsAsync()
    {
        for (var i = 0; i < _pages.Count; i++)
        {
            try
            {
                var path = Path.Combine(
                    TestContext.CurrentContext.WorkDirectory,
                    $"{TestContext.CurrentContext.Test.Name}_browser{i + 1}.png");
                await _pages[i].ScreenshotAsync(new PageScreenshotOptions { Path = path, FullPage = true });
                TestContext.AddTestAttachment(path, "Screenshot at failure");
            }
            catch { /* page already closed */ }
        }
    }
}
