using System;
using System.Threading;
using System.Threading.Tasks;
using Nodaly.AutomatedTests.Config;
using Nodaly.AutomatedTests.Interactions;
using Nodaly.AutomatedTests.TestData;

namespace Nodaly.AutomatedTests.Core;

/// <summary>
/// One-time, idempotent preparation of the common fixtures of the Test Plan, executed once per test run
/// no matter how many feature fixtures call it. Everything is done through the application's own UI.
///   * Doctor A has Monday availability covering 09:00 and 10:00 (the QA seed creates this dedicated schedule)
///   * Doctor A's slots on Date A are not occupied by leftovers of an earlier, aborted run
/// </summary>
public static class TestEnvironment
{
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static bool _prepared;

    public static async Task EnsurePreparedAsync()
    {
        await Gate.WaitAsync();
        try
        {
            if (_prepared) return;

            await using var context = await BrowserSetup.NewContextAsync();
            var page = await BrowserSetup.NewPageAsync(context);

            await new AuthInteractions(page).SignInAsync(TestSettings.ClinicA);

            // 09:00 and 10:00 must both be bookable slots -> window must run until at least 10:30.
            try
            {
                await new ClinicScheduleInteractions(page).EnsureWeeklyAvailabilityAsync(
                TestSettings.DoctorAName,
                DayOfWeek.Monday,
                coverFrom: new TimeOnly(9, 0),
                coverTo: new TimeOnly(10, 30),
                slotMinutes: TestSettings.SlotMinutes,
                addUntil: new TimeOnly(12, 0));
            }
            catch (InvalidOperationException ex)
            {
                throw new InvalidOperationException(
                    $"QA fixture setup failed for clinic '{TestSettings.ClinicA.Email}' and doctor '{TestSettings.DoctorAName}'. " +
                    "Verify the app connection string points to the seeded clinic_db. Run SQL/qa-fixtures.sql after the demo seed on a fresh test database. " +
                    ex.Message, ex);
            }

            if (TestSettings.ClearStaleBookings && TestSettings.DoctorAName == "QA Common Doctor")
            {
                var requests = new ClinicRequestsInteractions(page);
                await requests.CancelActiveAppointmentsAsync(TestSettings.DoctorAName, ScheduleDates.DateA);
                await requests.CancelActiveAppointmentsAsync(TestSettings.DoctorAName, ScheduleDates.DateA.AddDays(7));
            }

            _prepared = true;
        }
        finally
        {
            Gate.Release();
        }
    }
}
