using System;
using System.Linq;
using System.Threading.Tasks;
using Nodaly.AutomatedTests.Config;
using Nodaly.AutomatedTests.Core;
using Nodaly.AutomatedTests.Interactions;
using Nodaly.AutomatedTests.TestData;
using NUnit.Framework;

namespace Nodaly.AutomatedTests.Tests.F02_AppointmentStatusAndRescheduling;

[TestFixture]
[Category("F-02")]
[NonParallelizable]
[Description("F-02 Appointment Status and Rescheduling")]

internal class AppointmentStatusAndReschedulingTests : NodalyTestBase
{
    [Test(Description = "TC-06 Approve a pending request")]
    [Property("TestCaseId", "TC-06")]
    [Property("Requirement", "FR-06")]
    public async Task TC06_ApproveAPendingRequest()
    {
        var clinicPage = await CreateClinicSessionAsync();
        var x = await CreateAppointmentAsync(clinicPage, "A", DateA, F01TestData.Slot0900, "QA approve", approve: false);
        var clinic = new ClinicRequestActions(clinicPage);
        var requests = new ClinicRequestsInteractions(clinicPage);
        var myAppointments = new PatientAppointmentsInteractions(x.PatientPage);

        await clinic.OpenAsync("Pending", x.Patient.FullName);
        var pending = (await requests.GetRowsAsync()).Where(r => r.Id == x.Id).ToList();
        Assert.That(pending, Has.Count.EqualTo(1), "Step 1: X is listed under Pending.");
        Assert.Multiple(() =>
        {
            Assert.That(pending[0].Status, Is.EqualTo(F01TestData.StatusPending), "Step 1: X is Pending.");
            Assert.That(pending[0].HasApproveButton, Is.True, "Step 1: Approve is available.");
        });

        var flash = await clinic.ApproveAsync(x.Id);
        Assert.Multiple(() =>
        {
            Assert.That(flash.IsError, Is.False, $"Step 2: approval should be accepted: {flash.Text}");
            Assert.That(flash.Text, Does.Contain(WorkflowTestData.ApprovedMessage), "Step 2: confirmation message.");
        });

        await clinic.OpenAsync("Approved", x.Patient.FullName);
        await clinic.ReloadAsync();
        var clinicRows = (await requests.GetRowsAsync()).Where(r => r.Id == x.Id).ToList();
        await myAppointments.OpenAsync();
        await myAppointments.ReloadAsync();
        var patientRows = FindRows(await myAppointments.GetRowsAsync(), DateA, F01TestData.Slot0900, "QA approve");

        Assert.That(clinicRows, Has.Count.EqualTo(1), "Step 3: X appears once in Clinic A's Approved filter (same ID).");
        Assert.That(patientRows, Has.Count.EqualTo(1), "Step 3: X appears once in Patient A's list.");
        Assert.Multiple(() =>
        {
            Assert.That(clinicRows[0].Status, Is.EqualTo(F01TestData.StatusApproved), "Step 3: clinic-side status.");
            Assert.That(clinicRows[0].Date, Is.EqualTo(DateA), "Step 3: date unchanged.");
            Assert.That(clinicRows[0].Time, Is.EqualTo(F01TestData.Slot0900), "Step 3: time unchanged.");
            Assert.That(clinicRows[0].HasApproveButton, Is.False, "Step 3: nothing left to approve.");
            Assert.That(patientRows[0].Status, Is.EqualTo(F01TestData.StatusApproved), "Step 3: patient-side status.");
        });
    }

    [Test(Description = "TC-07 Cancel an approved appointment as patient")]
    [Property("TestCaseId", "TC-07")]
    [Property("Requirement", "FR-07")]
    public async Task TC07_CancelApprovedAppointmentAsPatient()
    {
        var clinicPage = await CreateClinicSessionAsync();
        var x = await CreateAppointmentAsync(clinicPage, "A", DateA, F01TestData.Slot0900, "QA cancel approved", approve: true);
        var myAppointments = new PatientAppointmentsInteractions(x.PatientPage);
        var cancel = new PatientCancelActions(x.PatientPage);
        var booking = new PatientBookingInteractions(x.PatientPage);
        var requests = new ClinicRequestsInteractions(clinicPage);

        await myAppointments.OpenAsync();
        var before = FindRows(await myAppointments.GetRowsAsync(), DateA, F01TestData.Slot0900, "QA cancel approved");
        Assert.That(before, Has.Count.EqualTo(1), "Step 1: X is listed.");
        Assert.That(before[0].Status, Is.EqualTo(F01TestData.StatusApproved), "Step 1: X is Approved.");

        var flash = await cancel.CancelFirstActiveAsync();
        Assert.Multiple(() =>
        {
            Assert.That(flash.IsError, Is.False, $"Step 2: cancellation should succeed: {flash.Text}");
            Assert.That(flash.Text, Does.Contain(WorkflowTestData.CancelledMessage), "Step 2: confirmation message.");
        });

        await myAppointments.OpenAsync();
        await myAppointments.ReloadAsync();
        var after = FindRows(await myAppointments.GetRowsAsync(), DateA, F01TestData.Slot0900, "QA cancel approved");
        await new ClinicRequestActions(clinicPage).OpenAsync(search: x.Patient.FullName);
        var clinicRows = (await requests.GetRowsAsync()).Where(r => r.Patient == x.Patient.FullName).ToList();

        Assert.That(after, Has.Count.EqualTo(1), "Step 3: X remains in the patient's list (not deleted).");
        Assert.That(clinicRows, Has.Count.EqualTo(1), "Step 3: no duplicate appointment.");
        Assert.Multiple(() =>
        {
            Assert.That(after[0].Status, Is.EqualTo("Cancelled"), "Step 3: patient-side status.");
            Assert.That(clinicRows[0].Id, Is.EqualTo(x.Id), "Step 3: same ID.");
            Assert.That(clinicRows[0].Status, Is.EqualTo("Cancelled"), "Step 3: clinic-side status.");
        });

        await booking.OpenPickerAsync(DoctorA, DateA);
        Assert.That(await booking.IsTimeOfferedAsync(F01TestData.Slot0900), Is.True, "Step 3: 09:00 is offered again.");
    }

    [Test(Description = "TC-08 Reschedule an approved appointment")]
    [Property("TestCaseId", "TC-08")]
    [Property("Requirement", "FR-08")]
    public async Task TC08_RescheduleApprovedAppointment()
    {
        var clinicPage = await CreateClinicSessionAsync();
        var x = await CreateAppointmentAsync(clinicPage, "A", DateA, F01TestData.Slot0900, "QA reschedule", approve: true);
        var clinic = new ClinicRequestActions(clinicPage);
        var requests = new ClinicRequestsInteractions(clinicPage);
        var myAppointments = new PatientAppointmentsInteractions(x.PatientPage);
        var booking = new PatientBookingInteractions(x.PatientPage);

        await clinic.OpenAsync(search: x.Patient.FullName);
        await clinic.OpenRescheduleAsync(x.Id);
        await clinic.ShowTimesAsync(DateB);
        Assert.That(await clinic.IsTimeOfferedAsync(F01TestData.Slot1000), Is.True, "Step 1: 10:00 is offered on Date B.");

        await clinic.SelectTimeAsync(F01TestData.Slot1000);
        var flash = await clinic.ConfirmNewTimeAsync();
        Assert.Multiple(() =>
        {
            Assert.That(flash.IsError, Is.False, $"Step 2: rescheduling should succeed: {flash.Text}");
            Assert.That(flash.Text, Does.Contain(WorkflowTestData.RescheduledMessage), "Step 2: confirmation message.");
        });

        await clinic.OpenAsync(search: x.Patient.FullName);
        await clinic.ReloadAsync();
        var clinicRows = (await requests.GetRowsAsync()).Where(r => r.Patient == x.Patient.FullName).ToList();
        await myAppointments.OpenAsync();
        await myAppointments.ReloadAsync();
        var patientRows = await myAppointments.GetRowsAsync();

        Assert.That(clinicRows, Has.Count.EqualTo(1), "Step 3: no duplicate X in the clinic list.");
        Assert.That(patientRows, Has.Count.EqualTo(1), "Step 3: no duplicate X in the patient list.");
        Assert.Multiple(() =>
        {
            Assert.That(clinicRows[0].Id, Is.EqualTo(x.Id), "Step 3: X keeps its ID.");
            Assert.That(clinicRows[0].Status, Is.EqualTo(F01TestData.StatusApproved), "Step 3: still Approved.");
            Assert.That(clinicRows[0].Date, Is.EqualTo(DateB), "Step 3: new date.");
            Assert.That(clinicRows[0].Time, Is.EqualTo(F01TestData.Slot1000), "Step 3: new time.");
            Assert.That(patientRows[0].Date, Is.EqualTo(DateB), "Step 3: patient sees the new date.");
            Assert.That(patientRows[0].Time, Is.EqualTo(F01TestData.Slot1000), "Step 3: patient sees the new time.");
            Assert.That(patientRows[0].Status, Is.EqualTo(F01TestData.StatusApproved), "Step 3: patient-side status.");
        });

        await booking.OpenPickerAsync(DoctorA, DateA);
        Assert.That(await booking.IsTimeOfferedAsync(F01TestData.Slot0900), Is.True, "Step 3: the old slot (Date A 09:00) is free.");
        await booking.OpenPickerAsync(DoctorA, DateB);
        Assert.That(await booking.IsTimeOfferedAsync(F01TestData.Slot1000), Is.False, "Step 3: the new slot (Date B 10:00) is occupied.");
    }

    [Test(Description = "TC-09 Reject rescheduling into a newly occupied slot")]
    [Property("TestCaseId", "TC-09")]
    [Property("Requirement", "FR-09")]
    public async Task TC09_RejectReschedulingIntoNewlyOccupiedSlot()
    {
        var clinicPage = await CreateClinicSessionAsync();
        var x = await CreateAppointmentAsync(clinicPage, "A", DateA, F01TestData.Slot0900, "QA reschedule conflict", approve: true);
        var clinic = new ClinicRequestActions(clinicPage);
        var requests = new ClinicRequestsInteractions(clinicPage);

        await clinic.OpenAsync(search: x.Patient.FullName);
        await clinic.OpenRescheduleAsync(x.Id);
        await clinic.ShowTimesAsync(DateB);
        Assert.That(await clinic.IsTimeOfferedAsync(F01TestData.Slot1000), Is.True, "Step 1: the target is initially offered.");
        await clinic.SelectTimeAsync(F01TestData.Slot1000);

        // Step 2: Patient B takes the target slot from a separate browser context.
        var (patientB, pageB) = await CreatePatientSessionAsync("B");
        var bookingB = new PatientBookingInteractions(pageB);
        await bookingB.OpenPickerAsync(DoctorA, DateB);
        var flashB = await bookingB.RequestAppointmentAsync(F01TestData.Slot1000, "QA conflict");
        Assert.That(flashB.IsError, Is.False, $"Step 2: Patient B's request should be accepted: {flashB.Text}");

        // Step 3: submit the stale clinic form (page not reloaded).
        var flash = await clinic.ConfirmNewTimeAsync();
        Assert.Multiple(() =>
        {
            Assert.That(flash.IsError, Is.True, "Step 3: the reschedule must be rejected.");
            Assert.That(flash.Text, Does.Contain(F01TestData.SlotUnavailableMessage), "Step 3: unavailable message.");
        });

        await clinic.OpenAsync();
        await clinic.ReloadAsync();
        var rows = await requests.GetRowsAsync();
        var rowsX = rows.Where(r => r.Patient == x.Patient.FullName).ToList();
        var rowsB = rows.Where(r => r.Patient == patientB.FullName).ToList();

        Assert.That(rowsX, Has.Count.EqualTo(1), "Step 4: X is not duplicated.");
        Assert.That(rowsB, Has.Count.EqualTo(1), "Step 4: B's appointment is not duplicated.");
        Assert.Multiple(() =>
        {
            Assert.That(rowsX[0].Id, Is.EqualTo(x.Id), "Step 4: X keeps its ID.");
            Assert.That(rowsX[0].Status, Is.EqualTo(F01TestData.StatusApproved), "Step 4: X remains Approved.");
            Assert.That(rowsX[0].Date, Is.EqualTo(DateA), "Step 4: X remains on Date A.");
            Assert.That(rowsX[0].Time, Is.EqualTo(F01TestData.Slot0900), "Step 4: X remains at 09:00.");
            Assert.That(rowsB[0].Status, Is.EqualTo(F01TestData.StatusPending), "Step 4: B retains a Pending appointment.");
            Assert.That(rowsB[0].Date, Is.EqualTo(DateB), "Step 4: B retains Date B.");
            Assert.That(rowsB[0].Time, Is.EqualTo(F01TestData.Slot1000), "Step 4: B retains 10:00.");
        });
    }

    [Test(Description = "TC-10 Reject approval of a cancelled appointment")]
    [Property("TestCaseId", "TC-10")]
    [Property("Requirement", "FR-10")]
    public async Task TC10_RejectApprovalOfACancelledAppointment()
    {
        var clinicPage = await CreateClinicSessionAsync();
        var x = await CreateAppointmentAsync(clinicPage, "A", DateA, F01TestData.Slot0900, "QA stale approve", approve: false);
        var clinic = new ClinicRequestActions(clinicPage);
        var requests = new ClinicRequestsInteractions(clinicPage);
        var myAppointments = new PatientAppointmentsInteractions(x.PatientPage);
        var cancel = new PatientCancelActions(x.PatientPage);

        await clinic.OpenAsync(search: x.Patient.FullName);
        Assert.That(await clinic.HasApproveButtonAsync(x.Id), Is.True, "Step 1: Approve is available on the loaded page.");

        await myAppointments.OpenAsync();
        var cancelled = await cancel.CancelFirstActiveAsync();
        Assert.That(cancelled.IsError, Is.False, $"Step 2: cancellation should succeed: {cancelled.Text}");

        var flash = await clinic.ApproveAsync(x.Id);   // stale page, not reloaded
        Assert.Multiple(() =>
        {
            Assert.That(flash.IsError, Is.True, "Step 3: approval must be rejected.");
            Assert.That(flash.Text, Does.Contain(WorkflowTestData.OnlyPendingMessage), "Step 3: message.");
        });

        await clinic.OpenAsync(search: x.Patient.FullName);
        await clinic.ReloadAsync();
        var clinicRows = (await requests.GetRowsAsync()).Where(r => r.Patient == x.Patient.FullName).ToList();
        await myAppointments.OpenAsync();
        await myAppointments.ReloadAsync();
        var patientRows = await myAppointments.GetRowsAsync();

        Assert.That(clinicRows, Has.Count.EqualTo(1), "Step 4: no new appointment in the clinic list.");
        Assert.That(patientRows, Has.Count.EqualTo(1), "Step 4: no new appointment in the patient list.");
        Assert.Multiple(() =>
        {
            Assert.That(clinicRows[0].Id, Is.EqualTo(x.Id), "Step 4: same ID.");
            Assert.That(clinicRows[0].Status, Is.EqualTo("Cancelled"), "Step 4: X remains Cancelled.");
            Assert.That(clinicRows[0].HasApproveButton, Is.False, "Step 4: no approve action.");
            Assert.That(patientRows[0].Status, Is.EqualTo("Cancelled"), "Step 4: patient-side status.");
        });
    }
}

