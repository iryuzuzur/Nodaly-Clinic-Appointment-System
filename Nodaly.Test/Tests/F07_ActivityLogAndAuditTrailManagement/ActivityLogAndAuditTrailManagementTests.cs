using Nodaly.AutomatedTests.Config;
using Nodaly.AutomatedTests.Core;
using Nodaly.AutomatedTests.Interactions;
using Nodaly.AutomatedTests.TestData;
using NUnit.Framework;
using System;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace Nodaly.AutomatedTests.Tests.F07_ActivityLogAndAuditTrailManagement;

[TestFixture]
[Category("F-07")]
[NonParallelizable]
[Description("F-07 Activity Log and Audit Trail Management")]

internal class ActivityLogAndAuditTrailManagementTests : NodalyTestBase
{
    [Test(Description = "TC-31 Record an appointment approval in the audit trail")]
    [Property("TestCaseId", "TC-31")]
    [Property("Requirement", "FR-31")]
    public async Task TC31_RecordAppointmentApprovalInAuditTrail()
    {
        var clinicPage = await CreateClinicSessionAsync();
        var x = await CreateAppointmentAsync(clinicPage, "A", DateA, F01TestData.Slot0900, "QA audit approve", approve: false);
        var adminPage = await CreateAdminSessionAsync();
        var log = new AdminActivityLogActions(adminPage);
        var clinic = new ClinicRequestActions(clinicPage);
        var action = $"Approved appointment #{x.Id}";

        await log.OpenAsync(action);
        Assert.That((await log.GetRowsAsync()).Where(r => r.Action == action).ToList(), Is.Empty,
            "Precondition: no approval audit entry for X exists yet.");

        await clinic.OpenAsync(search: x.Patient.FullName);
        var start = DateTime.Now;
        var flash = await clinic.ApproveAsync(x.Id);
        var end = DateTime.Now;
        Assert.Multiple(() =>
        {
            Assert.That(flash.IsError, Is.False, $"Step 1: approval should succeed: {flash.Text}");
            Assert.That(flash.Text, Does.Contain(WorkflowTestData.ApprovedMessage), "Step 1: X is approved.");
        });

        await log.OpenAsync(action);
        var rows = (await log.GetRowsAsync()).Where(r => r.Action == action).ToList();
        Assert.That(rows, Has.Count.EqualTo(1), "Step 3: exactly one approval audit row for X.");
        Assert.Multiple(() =>
        {
            Assert.That(rows[0].User, Is.EqualTo(TestSettings.ClinicA.Email).IgnoreCase, "Step 3: acting clinic user.");
            Assert.That(rows[0].Record, Is.EqualTo($"Appointments #{x.Id}"), "Step 3: table and record ID.");
            Assert.That(DateTime.TryParseExact(rows[0].When, "MMM d, yyyy h:mm tt", TestSettings.UiCulture,
                DateTimeStyles.None, out var stamp), Is.True, $"Step 3: the time '{rows[0].When}' can be read.");
            var startMinute = new DateTime(start.Year, start.Month, start.Day, start.Hour, start.Minute, 0);
            var stampOk = DateTime.TryParseExact(rows[0].When, "MMM d, yyyy h:mm tt", TestSettings.UiCulture, DateTimeStyles.None, out var s)
                          && s >= startMinute && s <= end;
            Assert.That(stampOk, Is.True, "Step 3: the action time lies within the captured interval (minute precision).");
        });
    }

    [Test(Description = "TC-32 Do not log a rejected approval as successful")]
    [Property("TestCaseId", "TC-32")]
    [Property("Requirement", "FR-32")]
    public async Task TC32_DoNotLogRejectedApprovalAsSuccessful()
    {
        var clinicPage = await CreateClinicSessionAsync();
        var x = await CreateAppointmentAsync(clinicPage, "A", DateA, F01TestData.Slot0900, "QA audit rejected", approve: false);
        var clinic = new ClinicRequestActions(clinicPage);
        var requests = new ClinicRequestsInteractions(clinicPage);
        var cancelAction = $"Cancelled appointment #{x.Id}";
        var approveAction = $"Approved appointment #{x.Id}";

        await clinic.OpenAsync(search: x.Patient.FullName);   // retain the loaded Pending row
        var myAppointments = new PatientAppointmentsInteractions(x.PatientPage);
        await myAppointments.OpenAsync();
        var cancelled = await new PatientCancelActions(x.PatientPage).CancelFirstActiveAsync();
        Assert.That(cancelled.IsError, Is.False, $"Step 1: cancellation should succeed: {cancelled.Text}");

        var adminPage = await CreateAdminSessionAsync();
        var log = new AdminActivityLogActions(adminPage);
        await log.OpenAsync(cancelAction);
        Assert.That((await log.GetRowsAsync()).Where(r => r.Action == cancelAction).ToList(), Has.Count.EqualTo(1),
            "Step 1: a patient cancellation audit row exists.");

        var flash = await clinic.ApproveAsync(x.Id);   // stale row
        Assert.Multiple(() =>
        {
            Assert.That(flash.IsError, Is.True, "Step 2: approval must be rejected.");
            Assert.That(flash.Text, Does.Contain(WorkflowTestData.OnlyPendingMessage), "Step 2: message.");
        });

        await log.OpenAsync($"appointment #{x.Id}");
        var rows = await log.GetRowsAsync();
        var cancelRows = rows.Where(r => r.Action == cancelAction).ToList();
        Assert.That(cancelRows, Has.Count.EqualTo(1), "Step 3: exactly one cancellation row.");
        Assert.Multiple(() =>
        {
            Assert.That(cancelRows[0].User, Is.EqualTo(x.Patient.Email).IgnoreCase, "Step 3: the cancellation is by Patient A.");
            Assert.That(rows.Where(r => r.Action == approveAction).ToList(), Is.Empty, "Step 3: no approval row for X.");
        });

        await clinic.OpenAsync(search: x.Patient.FullName);
        var clinicRows = (await requests.GetRowsAsync()).Where(r => r.Id == x.Id).ToList();
        Assert.That(clinicRows, Has.Count.EqualTo(1), "Step 3: X is listed once.");
        Assert.That(clinicRows[0].Status, Is.EqualTo("Cancelled"), "Step 3: X remains Cancelled.");
    }

    [Test(Description = "TC-33 Log consultation changes without clinical content")]
    [Property("TestCaseId", "TC-33")]
    [Property("Requirement", "FR-33")]
    public async Task TC33_LogConsultationChangesWithoutClinicalContent()
    {
        var clinicPage = await CreateClinicSessionAsync();
        var x = await CreateAppointmentAsync(clinicPage, "A", DateA, F01TestData.Slot0900, "QA audit consultation", approve: true);
        var doctor = new DoctorConsultationActions(await CreateDoctorSessionAsync());
        var name = x.Patient.FullName;
        var created = $"Created consultation record for appointment #{x.Id}";
        var updated = $"Updated consultation record for appointment #{x.Id}";

        var first = await doctor.WriteRecordAsync(name, Today, "QA-DIAG-26", "QA-NOTES-26");
        Assert.That(first.IsError, Is.False, $"Step 1: the record should be saved: {first.Text}");
        var second = await doctor.WriteRecordAsync(name, Today, "QA-DIAG-26", "QA-UPDATE-26");
        Assert.That(second.IsError, Is.False, $"Step 2: the update should be saved: {second.Text}");

        var log = new AdminActivityLogActions(await CreateAdminSessionAsync());
        await log.OpenAsync($"consultation record for appointment #{x.Id}");
        var rows = await log.GetRowsAsync();

        Assert.That(rows, Has.Count.EqualTo(2), "Step 2/3: exactly two consultation audit rows exist for X.");
        var createdRow = rows.Where(r => r.Action == created).ToList();
        var updatedRow = rows.Where(r => r.Action == updated).ToList();
        Assert.That(createdRow, Has.Count.EqualTo(1), "Step 3: the 'Created' action is present.");
        Assert.That(updatedRow, Has.Count.EqualTo(1), "Step 3: the 'Updated' action is present.");
        Assert.Multiple(() =>
        {
            Assert.That(createdRow[0].User, Is.EqualTo(TestSettings.DoctorAAccount.Email).IgnoreCase, "Step 2: 'Created' by Doctor A.");
            Assert.That(updatedRow[0].User, Is.EqualTo(TestSettings.DoctorAAccount.Email).IgnoreCase, "Step 2: 'Updated' by Doctor A.");
            Assert.That(createdRow[0].Record, Does.StartWith("ConsultationRecords #"), "Step 3: record link.");
            Assert.That(updatedRow[0].Record, Is.EqualTo(createdRow[0].Record), "Step 2: both rows point to the same record R.");
        });

        var pageText = await log.GetPageTextAsync();
        foreach (var marker in new[] { "QA-DIAG-26", "QA-NOTES-26", "QA-UPDATE-26" })
        {
            Assert.That(pageText, Does.Not.Contain(marker), $"Step 3: '{marker}' must not appear in the audit trail.");
            Assert.That(rows.Any(r => r.Action.Contains(marker)), Is.False, $"Step 3: '{marker}' must not be in an audit action.");
        }
    }

    [Test(Description = "TC-34 Search audit entries by action or actor email")]
    [Property("TestCaseId", "TC-34")]
    [Property("Requirement", "FR-34")]
    public async Task TC34_SearchAuditEntriesByActionOrActorEmail()
    {
        const string token = "QA-AUDIT-MATCH";
        var log = new AdminActivityLogActions(await CreateAdminSessionAsync());

        await log.OpenAsync();
        await log.SearchAsync(token);
        var matched = await log.GetRowsAsync();
        var l1 = matched.Where(r => r.Action == "QA-AUDIT-MATCH" && !r.User.Contains(token, StringComparison.OrdinalIgnoreCase)).ToList();
        var l2 = matched.Where(r => r.Action == "QA other" && r.User.Equals("QA-AUDIT-MATCH@example.test", StringComparison.OrdinalIgnoreCase)).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(matched, Has.Count.EqualTo(2), "Step 1: exactly two entries match.");
            Assert.That(l1, Has.Count.EqualTo(1), "Step 1: L1 matches by action.");
            Assert.That(l2, Has.Count.EqualTo(1), "Step 1: L2 matches by actor email.");
            Assert.That(matched.Any(r => r.Action == "QA unrelated action"), Is.False, "Step 1: L3 is excluded.");
        });
        Assert.That(await log.GetHeaderTextAsync(), Does.Match(@"\b2 entries\."), "Step 1: total is 2 entries.");

        await log.SearchAsync("QA-AUDIT-NONE");
        Assert.Multiple(async () =>
        {
            Assert.That(await log.GetEmptyNoticeAsync(), Does.Contain("No activity found."), "Step 2: empty-result message.");
            Assert.That(await log.GetRowsAsync(), Is.Empty, "Step 2: no rows.");
            Assert.That(await log.GetHeaderTextAsync(), Does.Match(@"\b0 entries\."), "Step 2: total is 0 entries.");
        });

        await log.ResetAsync();
        var all = await log.GetRowsAsync();
        while (await log.HasNextAsync())
        {
            await log.ClickNextAsync();
            all.AddRange(await log.GetRowsAsync());
        }
        Assert.Multiple(() =>
        {
            Assert.That(all.Count(r => r.Action == "QA-AUDIT-MATCH"), Is.EqualTo(1), "Step 3: L1 present once.");
            Assert.That(all.Count(r => r.Action == "QA other"), Is.EqualTo(1), "Step 3: L2 present once.");
            Assert.That(all.Count(r => r.Action == "QA unrelated action"), Is.EqualTo(1), "Step 3: L3 present once.");
            Assert.That(all.Where(r => r.Action == "QA-AUDIT-MATCH").Single(), Is.EqualTo(l1[0]), "Step 3: L1 unchanged.");
            Assert.That(all.Where(r => r.Action == "QA other").Single(), Is.EqualTo(l2[0]), "Step 3: L2 unchanged.");
        });
    }

    [Test(Description = "TC-35 Paginate audit records at the 50-entry boundary")]
    [Property("TestCaseId", "TC-35")]
    [Property("Requirement", "FR-35")]
    public async Task TC35_PaginateAuditRecordsAt50EntryBoundary()
    {
        var log = new AdminActivityLogActions(await CreateAdminSessionAsync());
        var expectedPage1 = Enumerable.Range(2, 50).Reverse().Select(n => $"QA-PAGE-{n:00}").ToList();   // 51 … 02

        await log.OpenAsync();
        await log.SearchAsync("QA-PAGE-");
        var page1 = (await log.GetRowsAsync()).Select(r => r.Action).ToList();
        Assert.Multiple(async () =>
        {
            Assert.That(await log.GetHeaderTextAsync(), Does.Match(@"\b51 entries\."), "Step 1: 51 entries.");
            Assert.That(await log.GetPagerTextAsync(), Is.EqualTo("Page 1 of 2"), "Step 1: page indicator.");
        });
        Assert.That(page1, Is.EqualTo(expectedPage1), "Step 1: exactly 50 actions in order 51 through 02.");

        await log.ClickNextAsync();
        var page2 = (await log.GetRowsAsync()).Select(r => r.Action).ToList();
        Assert.Multiple(async () =>
        {
            Assert.That(await log.GetPagerTextAsync(), Is.EqualTo("Page 2 of 2"), "Step 2: page indicator.");
            Assert.That(page2, Is.EqualTo(new List<string> { "QA-PAGE-01" }), "Step 2: exactly one row, QA-PAGE-01.");
            Assert.That(page2.Intersect(page1), Is.Empty, "Step 2: no overlap with page 1.");
        });

        await log.ClickPreviousAsync();
        var page1Again = (await log.GetRowsAsync()).Select(r => r.Action).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(page1Again, Is.EqualTo(page1), "Step 3: page 1 returns the same 50 actions in the same order.");
            Assert.That(page1Again.Concat(page2).Distinct().Count(), Is.EqualTo(51), "Step 3: all 51 records covered exactly once.");
        });
    }
}
