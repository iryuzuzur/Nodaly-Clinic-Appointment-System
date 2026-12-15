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
using System.Linq;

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
    public Task PrepareCommonFixturesAsync() => GetType().Namespace?.Contains("F06_") == true
        ? Task.CompletedTask : TestEnvironment.EnsurePreparedAsync();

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

    protected static DateOnly DateB => DateA.AddDays(7);
    protected static DateOnly Today => DateOnly.FromDateTime(DateTime.Now);

    /// <summary>A patient, their browser page and the appointment ID read from the clinic's Requests list.</summary>
    protected sealed record BookedAppointment(PatientAccount Patient, IPage PatientPage, int Id);

    protected async Task<IPage> CreateDoctorSessionAsync()
    {
        var page = await NewPageAsync();
        await new AuthInteractions(page).SignInAsync(TestSettings.DoctorAAccount);
        return page;
    }

    protected async Task<IPage> CreateAdminSessionAsync()
    {
        var page = await NewPageAsync();
        await new AuthInteractions(page).SignInAsync(TestSettings.AdminAccount);
        return page;
    }

    /// <summary>Test setup through the UI: new patient requests the slot; optionally the clinic approves it.</summary>
    protected async Task<BookedAppointment> CreateAppointmentAsync(
        IPage clinicPage, string label, DateOnly date, TimeOnly time, string reason, bool approve)
    {
        var (patient, page) = await CreatePatientSessionAsync(label);
        var booking = new PatientBookingInteractions(page);
        await booking.OpenPickerAsync(DoctorA, date);
        var flash = await booking.RequestAppointmentAsync(time, reason);
        Assert.That(flash.IsError, Is.False, $"Setup: the request was rejected: {flash.Text}");

        var requests = new ClinicRequestsInteractions(clinicPage);
        await requests.OpenAsync(patient.FullName);
        var rows = (await requests.GetRowsAsync())
            .Where(r => r.Patient == patient.FullName && r.Date == date && r.Time == time).ToList();
        Assert.That(rows, Has.Count.EqualTo(1), "Setup: the new appointment must appear once in Clinic Requests.");
        var id = rows[0].Id;

        if (approve)
        {
            var approved = await new ClinicRequestActions(clinicPage).ApproveAsync(id);
            Assert.That(approved.IsError, Is.False, $"Setup: approval failed: {approved.Text}");
        }
        return new BookedAppointment(patient, page, id);
    }

    protected static List<PatientAppointmentRow> FindRows(
        IEnumerable<PatientAppointmentRow> rows, DateOnly date, TimeOnly time, string reason) =>
        rows.Where(r => r.Doctor == DoctorA && r.Date == date && r.Time == time && r.Reason == reason).ToList();

    /// <summary>
    /// F-03 fixture: replaces ALL Monday windows of Doctor A with the given ones and registers a teardown that
    /// restores the shared F-01/F-02 fixture (Monday 09:00–12:00) so later tests are not affected.
    /// </summary>
    protected async Task<ClinicScheduleManagement> PrepareMondayScheduleAsync(
        IPage clinicPage, params (TimeOnly From, TimeOnly To)[] windows)
    {
        var schedule = new ClinicScheduleManagement(clinicPage);
        await schedule.OpenAsync(DoctorA);
        OnTeardown(RestoreMondayAvailabilityAsync);          // registered first so it still runs if setup fails midway
        await schedule.RemoveAllOnDayAsync(DayOfWeek.Monday);
        foreach (var w in windows)
        {
            var flash = await schedule.AddAsync(DayOfWeek.Monday, w.From, w.To);
            Assert.That(flash.IsError, Is.False, $"Setup: could not add {w.From}-{w.To}: {flash.Text}");
        }
        return schedule;
    }

    private async Task RestoreMondayAvailabilityAsync()
    {
        await using var context = await BrowserSetup.NewContextAsync();
        var page = await BrowserSetup.NewPageAsync(context);
        await new AuthInteractions(page).SignInAsync(TestSettings.ClinicA);
        var schedule = new ClinicScheduleManagement(page);
        await schedule.OpenAsync(DoctorA);
        await schedule.RemoveAllOnDayAsync(DayOfWeek.Monday);
        await schedule.AddAsync(DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(12, 0));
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
