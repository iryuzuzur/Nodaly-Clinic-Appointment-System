using Nodaly.AutomatedTests.Core;
using Nodaly.AutomatedTests.Interactions;
using Nodaly.AutomatedTests.TestData;
using NUnit.Framework;
using System;
using System.Linq;
using System.Threading.Tasks;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace Nodaly.AutomatedTests.Tests.F03_DoctorScheduleManagement;

[TestFixture]
[Category("F-03")]
[NonParallelizable]
[Description("F-03 Doctor Schedule Management")]

internal class DoctorScheduleManagementTests : NodalyTestBase
{
    [Test(Description = "TC-11 Create recurring weekly availability")]
    [Property("TestCaseId", "TC-11")]
    [Property("Requirement", "FR-11")]
    public async Task TC11_CreateRecurringWeeklyAvailability()
    {
        var clinicPage = await CreateClinicSessionAsync();
        var schedule = await PrepareMondayScheduleAsync(clinicPage);   // Doctor A has no Monday schedule

        var flash = await schedule.AddAsync(DayOfWeek.Monday, new TimeOnly(13, 0), new TimeOnly(15, 0));
        Assert.Multiple(() =>
        {
            Assert.That(flash.IsError, Is.False, $"Step 2: the schedule should be accepted: {flash.Text}");
            Assert.That(flash.Text, Does.Contain(WorkflowTestData.ScheduleAddedMessage), "Step 2: message.");
        });

        await schedule.ReloadAsync();
        var monday = (await schedule.GetRowsAsync()).Where(r => r.Day == "Monday").ToList();
        Assert.That(monday, Has.Count.EqualTo(1), "Step 2: one matching schedule row persists.");
        Assert.Multiple(() =>
        {
            Assert.That(monday[0].From, Is.EqualTo(new TimeOnly(13, 0)), "Step 2: start time.");
            Assert.That(monday[0].To, Is.EqualTo(new TimeOnly(15, 0)), "Step 2: end time.");
        });

        var (_, page) = await CreatePatientSessionAsync("A");
        var booking = new PatientBookingInteractions(page);
        var expected = new[] { "13:00", "13:30", "14:00", "14:30" };
        foreach (var date in new[] { DateA, DateB })
        {
            await booking.OpenPickerAsync(DoctorA, date);
            Assert.That(await PickerReader.GetOfferedTimeValuesAsync(page), Is.EqualTo(expected),
                $"Step 3: slots offered on {date:yyyy-MM-dd}.");
        }
    }

    [Test(Description = "TC-12 Reject overlapping availability")]
    [Property("TestCaseId", "TC-12")]
    [Property("Requirement", "FR-12")]
    public async Task TC12_RejectOverlappingAvailability()
    {
        var clinicPage = await CreateClinicSessionAsync();
        var schedule = await PrepareMondayScheduleAsync(clinicPage, (new TimeOnly(9, 0), new TimeOnly(12, 0)));

        var baseline = await schedule.GetRowsAsync();
        Assert.That(baseline.Where(r => r.Day == "Monday" && r.From == new TimeOnly(9, 0) && r.To == new TimeOnly(12, 0)).ToList(),
            Has.Count.EqualTo(1), "Step 1: Monday 09:00-12:00 exists.");

        var flash = await schedule.AddAsync(DayOfWeek.Monday, new TimeOnly(10, 0), new TimeOnly(11, 0));
        Assert.Multiple(() =>
        {
            Assert.That(flash.IsError, Is.True, "Step 2: the overlap must be rejected.");
            Assert.That(flash.Text, Does.Contain(WorkflowTestData.OverlapMessage), "Step 2: overlap validation message.");
        });

        await schedule.ReloadAsync();
        var after = await schedule.GetRowsAsync();
        Assert.That(after, Is.EqualTo(baseline), "Step 3: no new schedule exists; the original window is unchanged.");
    }

    [Test(Description = "TC-13 Reject equal start and end times")]
    [Property("TestCaseId", "TC-13")]
    [Property("Requirement", "FR-13")]
    public async Task TC13_RejectEqualStartAndEndTimes()
    {
        var clinicPage = await CreateClinicSessionAsync();
        var schedule = await PrepareMondayScheduleAsync(clinicPage);   // no Monday schedule

        var flash = await schedule.AddAsync(DayOfWeek.Monday, new TimeOnly(10, 0), new TimeOnly(10, 0));
        Assert.Multiple(() =>
        {
            Assert.That(flash.IsError, Is.True, "Step 2: zero-duration interval must be rejected.");
            Assert.That(flash.Text, Does.Contain(WorkflowTestData.StartBeforeEndMessage), "Step 2: message.");
        });

        await schedule.ReloadAsync();
        Assert.That((await schedule.GetRowsAsync()).Where(r => r.Day == "Monday").ToList(), Is.Empty,
            "Step 3: no schedule is created.");

        var (_, page) = await CreatePatientSessionAsync("A");
        await new PatientBookingInteractions(page).OpenPickerAsync(DoctorA, DateA);
        Assert.That(await PickerReader.GetOfferedTimeValuesAsync(page), Is.Empty, "Step 3: no slots are generated.");
    }

    [Test(Description = "TC-14 Generate only complete appointment slots")]
    [Property("TestCaseId", "TC-14")]
    [Property("Requirement", "FR-14")]
    public async Task TC14_GenerateOnlyCompleteAppointmentSlots()
    {
        var clinicPage = await CreateClinicSessionAsync();
        var schedule = await PrepareMondayScheduleAsync(clinicPage);
        var added = await schedule.AddAsync(DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(11, 15), slotMinutes: 20);
        Assert.That(added.IsError, Is.False, $"Setup: 20-minute availability must be accepted: {added.Text}");

        var (_, page) = await CreatePatientSessionAsync("A");
        var booking = new PatientBookingInteractions(page);
        await booking.OpenPickerAsync(DoctorA, DateA);

        var values = await PickerReader.GetOfferedTimeValuesAsync(page);
        Assert.That(values, Is.EqualTo(new[] { "09:00", "09:20", "09:40", "10:00", "10:20", "10:40" }),
            "Step 3: exactly six ordered 20-minute slots; 11:00 is excluded because it would end at 11:20.");
        Assert.That(values, Does.Not.Contain("11:00"), "Step 3: 11:00 must not be offered.");
    }

    [Test(Description = "TC-15 Remove weekly availability")]
    [Property("TestCaseId", "TC-15")]
    [Property("Requirement", "FR-15")]
    public async Task TC15_RemoveWeeklyAvailability()
    {
        var clinicPage = await CreateClinicSessionAsync();
        var schedule = await PrepareMondayScheduleAsync(clinicPage, (new TimeOnly(13, 0), new TimeOnly(14, 0)));

        var (_, page) = await CreatePatientSessionAsync("A");
        var booking = new PatientBookingInteractions(page);
        await booking.OpenPickerAsync(DoctorA, DateA);
        Assert.Multiple(async () =>
        {
            Assert.That(await booking.IsTimeOfferedAsync(new TimeOnly(13, 0)), Is.True, "Step 1: 13:00 is offered.");
            Assert.That(await booking.IsTimeOfferedAsync(new TimeOnly(13, 30)), Is.True, "Step 1: 13:30 is offered.");
        });

        await schedule.OpenAsync(DoctorA);
        var rows = await schedule.GetRowsAsync();
        var index = rows.FindIndex(r => r.Day == "Monday" && r.From == new TimeOnly(13, 0) && r.To == new TimeOnly(14, 0));
        Assert.That(index, Is.GreaterThanOrEqualTo(0), "Step 2: schedule S is listed.");
        var flash = await schedule.RemoveRowAsync(index);
        Assert.Multiple(() =>
        {
            Assert.That(flash.IsError, Is.False, $"Step 2: removal should succeed: {flash.Text}");
            Assert.That(flash.Text, Does.Contain(WorkflowTestData.ScheduleRemovedMessage), "Step 2: message.");
        });

        await schedule.ReloadAsync();
        Assert.That((await schedule.GetRowsAsync()).Where(r => r.Day == "Monday").ToList(), Is.Empty, "Step 3: S no longer exists.");

        await booking.OpenPickerAsync(DoctorA, DateA);
        Assert.That(await PickerReader.GetOfferedTimeValuesAsync(page), Is.Empty, "Step 3: neither 13:00 nor 13:30 is offered.");
    }

}

