using Microsoft.Playwright;
using Nodaly.AutomatedTests.Config;
using Nodaly.AutomatedTests.Core;
using Nodaly.AutomatedTests.Interactions;
using Nodaly.AutomatedTests.Models;
using Nodaly.AutomatedTests.TestData;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Nodaly.AutomatedTests.Tests.F06_Clinic_Application_Management;

[TestFixture]
[Category("F-06")]
[NonParallelizable]
[Description("F-06 Appointment Tracking and Monitoring")]

internal class AppointmentTrackingAndMonitoringTests : NodalyTestBase
{
    // Fixture rows are created by the F-06 SQL seed script. These tests only READ pages.

    private async Task<IPage> SignInAsync(Account account)
    {
        var page = await NewPageAsync();
        await new AuthInteractions(page).SignInAsync(account);
        return page;
    }

    private static List<AdminAppointmentRow> Tagged(IEnumerable<AdminAppointmentRow> rows, string prefix) =>
        rows.Where(r => r.Reason.StartsWith(prefix, StringComparison.Ordinal)).OrderBy(r => r.Id).ToList();

    [Test(Description = "TC-26 Filter system-wide appointments by status")]
    [Property("TestCaseId", "TC-26")]
    [Property("Requirement", "FR-26")]
    public async Task TC26_FilterAppointmentsByStatus()
    {
        var expected = F06TestData.Tc26;
        var admin = new AdminAppointmentsActions(await CreateAdminSessionAsync());

        // Step 1: All shows the eight fixture appointments with correct patient, doctor, clinic and status.
        await admin.OpenAsync();
        var all = Tagged(await admin.GetRowsAsync(), F06TestData.Tc26Prefix);
        Assert.That(all, Has.Count.EqualTo(8), "Step 1: all eight fixture appointments are listed in All.");
        Assert.That(all.Select(r => r.Reason), Is.Unique, "Step 1: no fixture appointment is listed twice.");
        Assert.Multiple(() =>
        {
            foreach (var e in expected)
            {
                var row = all.FirstOrDefault(r => r.Reason == e.Reason);
                Assert.That(row, Is.Not.Null, $"Step 1: {e.Reason} is listed.");
                if (row == null) continue;
                Assert.That(row.Patient, Is.EqualTo(e.Patient), $"Step 1: {e.Reason} patient.");
                Assert.That(row.Doctor, Is.EqualTo(e.Doctor), $"Step 1: {e.Reason} doctor.");
                Assert.That(row.Clinic, Is.EqualTo(e.Clinic), $"Step 1: {e.Reason} clinic.");
                Assert.That(row.Status, Is.EqualTo(e.Status), $"Step 1: {e.Reason} status.");
            }
        });

        // Step 2: each status tab returns exactly its two fixture IDs, one per clinic.
        foreach (var status in new[] { "Pending", "Approved", "Completed", "Cancelled" })
        {
            await admin.SelectTabAsync(status);
            var visible = await admin.GetRowsAsync();
            var rows = Tagged(visible, F06TestData.Tc26Prefix);
            var wanted = expected.Where(e => e.Status == status).ToList();
            Assert.Multiple(() =>
            {
                Assert.That(visible.All(r => r.Status == status), Is.True, $"Step 2: the {status} tab shows only {status} rows.");
                Assert.That(rows.Select(r => r.Reason), Is.EquivalentTo(wanted.Select(w => w.Reason)),
                    $"Step 2: the {status} tab returns exactly the two seeded {status} appointments.");
                Assert.That(rows.Select(r => r.Clinic), Is.EquivalentTo(wanted.Select(w => w.Clinic)),
                    $"Step 2: the two {status} appointments belong to different clinics.");
                foreach (var r in rows)
                    Assert.That(r.Id, Is.EqualTo(all.FirstOrDefault(a => a.Reason == r.Reason)?.Id),
                        $"Step 2: {r.Reason} keeps the same ID as in All.");
            });
        }

        // Step 3: back to All after a reload; the fixture is exactly as in Step 1 (nothing was changed).
        await admin.SelectTabAsync(null);
        await admin.ReloadAsync();
        var after = Tagged(await admin.GetRowsAsync(), F06TestData.Tc26Prefix);
        Assert.That(after, Is.EqualTo(all), "Step 3: all eight ID/status pairs match Step 1; no appointment changed.");
    }

    [Test(Description = "TC-27 Search clinic appointments within a status filter")]
    [Property("TestCaseId", "TC-27")]
    [Property("Requirement", "FR-27")]
    public async Task TC27_SearchClinicAppointmentsWithinStatusFilter()
    {
        const string match = "QA Match";

        // Baseline of X, Y, Z and W (IDs are read from the admin list by their reason tags).
        var admin = new AdminAppointmentsActions(await CreateAdminSessionAsync());
        await admin.OpenAsync();
        var baseline = Tagged(await admin.GetRowsAsync(), F06TestData.Tc27Prefix);
        Assert.That(baseline, Has.Count.EqualTo(4), "Precondition: X, Y, Z and W are seeded.");
        int IdOf(string reason) => baseline.Single(r => r.Reason == reason).Id;
        int x = IdOf("TC27-X"), y = IdOf("TC27-Y"), z = IdOf("TC27-Z"), w = IdOf("TC27-W");
        Assert.That(baseline.Single(r => r.Id == w).Clinic, Is.EqualTo(F06TestData.ClinicBName), "Precondition: W belongs to Clinic B.");

        var clinicPage = await CreateClinicSessionAsync();               // Clinic A
        var requests = new ClinicRequestActions(clinicPage);
        var list = new ClinicRequestsInteractions(clinicPage);
        var search = new ClinicRequestSearchActions(clinicPage);

        // Step 1: Pending tab lists X and Y; Z (Approved) and W (Clinic B) are absent.
        await requests.OpenAsync();
        await search.SelectTabAsync("Pending");
        var pending = await list.GetRowsAsync();
        var pendingIds = pending.Select(r => r.Id).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(pendingIds, Does.Contain(x), "Step 1: X is listed under Pending.");
            Assert.That(pendingIds, Does.Contain(y), "Step 1: Y is listed under Pending.");
            Assert.That(pendingIds, Does.Not.Contain(z), "Step 1: Z is Approved and must be absent.");
            Assert.That(pendingIds, Does.Not.Contain(w), "Step 1: W belongs to Clinic B and must be absent.");
            Assert.That(pending.All(r => r.Status == "Pending"), Is.True, "Step 1: only Pending rows are shown.");
        });

        // Step 2: search "QA Match" inside the Pending filter -> exactly X (patient match) and Y (doctor match).
        await search.SearchAsync(match);
        var found = await list.GetRowsAsync();
        Assert.Multiple(() =>
        {
            Assert.That(found.Select(r => r.Id), Is.EquivalentTo(new[] { x, y }), "Step 2: exactly X and Y are returned.");
            Assert.That(found.All(r => r.Status == "Pending"), Is.True, "Step 2: both are Pending.");
            Assert.That(found.FirstOrDefault(r => r.Id == x)?.Patient, Is.EqualTo(match), "Step 2: X matches by patient name.");
            Assert.That(found.FirstOrDefault(r => r.Id == y)?.Doctor, Is.EqualTo(match), "Step 2: Y matches by doctor name.");
        });

        // Step 3: a search without a match shows no rows; the four stored appointments are unchanged.
        await search.SearchAsync("QA NoMatch");
        var none = await list.GetRowsAsync();
        var notice = await search.GetEmptyNoticeAsync();
        Assert.Multiple(() =>
        {
            Assert.That(none, Is.Empty, "Step 3: no rows are returned.");
            Assert.That(notice, Does.Contain("No appointments found."), "Step 3: the empty notice is displayed.");
        });

        await admin.OpenAsync();
        var after = Tagged(await admin.GetRowsAsync(), F06TestData.Tc27Prefix);
        Assert.That(after, Is.EqualTo(baseline), "Step 3: X, Y, Z and W are unchanged.");
    }

    [Test(Description = "TC-28 Filter the doctor’s own appointment history")]
    [Property("TestCaseId", "TC-28")]
    [Property("Requirement", "FR-28")]
    public async Task TC28_FilterDoctorAppointmentHistory()
    {
        var history = new DoctorAppointmentsActions(await SignInAsync(F06TestData.Doctor28A));
        var seen = new List<string>();

        // Step 1: All -> exactly QA-X (Approved) and QA-Y (Completed).
        await history.OpenAsync();
        var all = await history.GetRowsAsync();
        seen.AddRange(all.Select(r => r.Reason));
        Assert.That(all.Select(r => (r.Reason, r.Status)),
            Is.EquivalentTo(new[] { ("QA-X", "Approved"), ("QA-Y", "Completed") }),
            "Step 1: exactly QA-X and QA-Y with their statuses.");

        // Step 2: Approved -> exactly QA-X.
        await history.SelectTabAsync("Approved");
        var approved = await history.GetRowsAsync();
        seen.AddRange(approved.Select(r => r.Reason));
        Assert.That(approved.Select(r => (r.Reason, r.Status)), Is.EquivalentTo(new[] { ("QA-X", "Approved") }),
            "Step 2: exactly QA-X as Approved.");

        // Step 3: Completed (after a reload) -> exactly QA-Y.
        await history.SelectTabAsync("Completed");
        await history.ReloadAsync();
        var completed = await history.GetRowsAsync();
        seen.AddRange(completed.Select(r => r.Reason));
        Assert.Multiple(() =>
        {
            Assert.That(completed.Select(r => (r.Reason, r.Status)), Is.EquivalentTo(new[] { ("QA-Y", "Completed") }),
                "Step 3: exactly QA-Y as Completed.");
            Assert.That(seen, Does.Not.Contain("QA-Z"), "Step 3: Doctor B's QA-Z never appears.");
            Assert.That(seen, Does.Not.Contain("QA-W"), "Step 3: Doctor B's QA-W never appears.");
        });
    }

    [Test(Description = "TC-29 Monitor bookings from today")]
    [Property("TestCaseId", "TC-29")]
    [Property("Requirement", "FR-29")]
    public async Task TC29_MonitorBookingsFromToday()
    {
        var today = Today;
        var schedule = new DoctorScheduleActions(await SignInAsync(F06TestData.Doctor29A));
        var expected = new List<DoctorBookedRow>
        {
            new DoctorBookedRow(today,              new TimeOnly(9, 0),  "QA F06 Patient 29A", "Pending"),
            new DoctorBookedRow(today,              new TimeOnly(10, 0), "QA F06 Patient 29B", "Approved"),
            new DoctorBookedRow(today.AddDays(1),   new TimeOnly(9, 0),  "QA F06 Patient 29C", "Approved"),
        };

        // Steps 1-2: A, B and C appear, in this order, with the seeded dates, times and statuses.
        await schedule.OpenAsync();
        var booked = await schedule.GetBookedAsync();
        Assert.That(booked, Is.EqualTo(expected), "Step 2: exactly A, B and C in chronological order.");

        // Step 3: reload; D (yesterday), E (Completed), F (Cancelled) and G (other doctor) stay excluded.
        await schedule.ReloadAsync();
        var reloaded = await schedule.GetBookedAsync();
        var names = reloaded.Select(r => r.Patient).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(reloaded, Is.EqualTo(expected), "Step 3: the three rows and their order are unchanged.");
            Assert.That(names, Does.Not.Contain("QA F06 Patient 29D"), "Step 3: D (yesterday) is excluded.");
            Assert.That(names, Does.Not.Contain("QA F06 Patient 29E"), "Step 3: E (Completed) is excluded.");
            Assert.That(names, Does.Not.Contain("QA F06 Patient 29F"), "Step 3: F (Cancelled) is excluded.");
            Assert.That(names, Does.Not.Contain("QA F06 Patient 29G"), "Step 3: G (other doctor) is excluded.");
        });
    }

    [Test(Description = "TC-30 Calculate doctor workload and patient totals")]
    [Property("TestCaseId", "TC-30")]
    [Property("Requirement", "FR-30")]
    public async Task TC30_CalculateDoctorWorkloadAndPatientTotals()
    {
        var today = Today;
        var page = await SignInAsync(F06TestData.Doctor30A);
        var dashboard = new DoctorDashboardActions(page);

        // Steps 1-2: Today, Records to write, Pending, Completed, Patients seen.
        await dashboard.OpenAsync();
        var stats = await dashboard.ReadStatsAsync();
        Assert.Multiple(() =>
        {
            Assert.That(stats.GetValueOrDefault("Today", -1), Is.EqualTo(2), "Step 1: Today = 2 (Doctor B's approved appointment today is excluded).");
            Assert.That(stats.GetValueOrDefault("Records to write", -1), Is.EqualTo(2), "Step 1: Records to write = 2 (today without record + yesterday).");
            Assert.That(stats.GetValueOrDefault("Pending", -1), Is.EqualTo(1), "Step 2: Pending = 1.");
            Assert.That(stats.GetValueOrDefault("Completed", -1), Is.EqualTo(3), "Step 2: Completed = 3.");
            Assert.That(stats.GetValueOrDefault("Patients seen", -1), Is.EqualTo(2), "Step 2: Patients seen = 2 distinct patients.");
        });

        // Step 3: reload -> same five values; and they agree with the doctor's own (scoped) appointment list.
        await dashboard.ReloadAsync();
        var again = await dashboard.ReadStatsAsync();
        Assert.That(again, Is.EqualTo(stats), "Step 3: the five values are unchanged after a reload.");

        var history = new DoctorAppointmentsActions(page);
        await history.OpenAsync();
        var rows = await history.GetRowsAsync();
        var approved = rows.Where(r => r.Status == "Approved").ToList();
        Assert.Multiple(() =>
        {
            Assert.That(rows, Has.Count.EqualTo(9), "Step 3: the doctor's own list holds exactly 9 appointments (Doctor B is excluded).");
            Assert.That(approved.Count(r => r.Date == today), Is.EqualTo(stats["Today"]), "Step 3: Today matches the list.");
            Assert.That(approved.Count(r => r.Date <= today && r.Record != "Saved"), Is.EqualTo(stats["Records to write"]),
                "Step 3: Records to write matches the list.");
            Assert.That(rows.Count(r => r.Status == "Pending"), Is.EqualTo(stats["Pending"]), "Step 3: Pending matches the list.");
            Assert.That(rows.Count(r => r.Status == "Completed"), Is.EqualTo(stats["Completed"]), "Step 3: Completed matches the list.");
            Assert.That(rows.Where(r => r.Status == "Completed").Select(r => r.Patient).Distinct().Count(), Is.EqualTo(stats["Patients seen"]),
                "Step 3: Patients seen matches the distinct completed patients.");
        });
    }
}