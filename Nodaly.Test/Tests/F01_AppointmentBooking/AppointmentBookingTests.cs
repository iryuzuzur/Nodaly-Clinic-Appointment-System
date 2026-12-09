using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Nodaly.AutomatedTests.Config;
using Nodaly.AutomatedTests.Core;
using Nodaly.AutomatedTests.Interactions;
using Nodaly.AutomatedTests.Models;
using Nodaly.AutomatedTests.TestData;
using NUnit.Framework;

namespace Nodaly.AutomatedTests.Tests.F01_AppointmentBooking;

[TestFixture]
[Category("F-01")]
[NonParallelizable]
[Description("F-01 Appointment Booking")]
public class AppointmentBookingTests : NodalyTestBase
{
    //apply 
    [Test(Description = "TC-01 Patient requests an available slot")]
    [Property("TestCaseId", "TC-01")]
    [Property("Requirement", "FR-01")]
    public async Task TC01_PatientRequestsAnAvailableSlot()
    {

        var (_, page) = await CreatePatientSessionAsync("A");
        var booking = new PatientBookingInteractions(page);
        var myAppointments = new PatientAppointmentsInteractions(page);

        await booking.OpenPickerAsync(DoctorA, DateA);
        Assert.That(await booking.IsTimeOfferedAsync(F01TestData.Slot0900), Is.True,
            "Step 1: 09:00 should be offered.");

        var flash = await booking.RequestAppointmentAsync(F01TestData.Slot0900, F01TestData.ReasonGeneralCheckup);
        Assert.Multiple(() =>
        {
            Assert.That(flash.IsError, Is.False, $"Step 2: the request should be accepted but was rejected: {flash.Text}");
            Assert.That(flash.Text, Does.Contain(F01TestData.RequestSentMessage), "Step 2: confirmation message.");
        });

        await myAppointments.OpenAsync();
        await myAppointments.ReloadAsync();
        var matches = Matching(await myAppointments.GetRowsAsync(), F01TestData.Slot0900, F01TestData.ReasonGeneralCheckup);
        Assert.That(matches, Has.Count.EqualTo(1), "Step 3: exactly one matching appointment must exist.");
        Assert.Multiple(() =>
        {
            Assert.That(matches[0].Status, Is.EqualTo(F01TestData.StatusPending), "Step 3: status.");
            Assert.That(matches[0].Clinic, Is.EqualTo(TestSettings.ClinicAName), "Step 3: clinic of Doctor A.");
        });

        await booking.OpenPickerAsync(DoctorA, DateA);
        Assert.That(await booking.IsTimeOfferedAsync(F01TestData.Slot0900), Is.False,
            "Step 4: 09:00 must no longer be available.");
    }
    //dungan apply
    [Test(Description = "TC-02 Reject a stale occupied slot")]
    [Property("TestCaseId", "TC-02")]
    [Property("Requirement", "FR-02")]
    public async Task TC02_RejectAStaleOccupiedSlot()
    {

        var (_, pageA) = await CreatePatientSessionAsync("A");
        var (_, pageB) = await CreatePatientSessionAsync("B");
        var bookingA = new PatientBookingInteractions(pageA);
        var bookingB = new PatientBookingInteractions(pageB);
        var appointmentsA = new PatientAppointmentsInteractions(pageA);
        var appointmentsB = new PatientAppointmentsInteractions(pageB);

        await bookingA.OpenPickerAsync(DoctorA, DateA);
        await bookingB.OpenPickerAsync(DoctorA, DateA);
        var offeredToA = await bookingA.IsTimeOfferedAsync(F01TestData.Slot0900);
        var offeredToB = await bookingB.IsTimeOfferedAsync(F01TestData.Slot0900);
        Assert.Multiple(() =>
        {
            Assert.That(offeredToA, Is.True, "Step 1: 09:00 offered to Patient A.");
            Assert.That(offeredToB, Is.True, "Step 1: 09:00 offered to Patient B.");
        });
        await bookingA.SelectTimeAsync(F01TestData.Slot0900);
        await bookingB.SelectTimeAsync(F01TestData.Slot0900);

        await bookingA.EnterReasonAsync(F01TestData.ReasonQaA);
        var flashA = await bookingA.SubmitRequestAsync();
        Assert.That(flashA.IsError, Is.False, $"Step 2: Patient A's request should be accepted: {flashA.Text}");

        await appointmentsA.OpenAsync();
        var firstCheck = Matching(await appointmentsA.GetRowsAsync(), F01TestData.Slot0900, F01TestData.ReasonQaA);
        Assert.That(firstCheck, Has.Count.EqualTo(1), "Step 2: A must have one Pending appointment.");
        Assert.That(firstCheck[0].Status, Is.EqualTo(F01TestData.StatusPending), "Step 2: A's status.");

        await bookingB.EnterReasonAsync(F01TestData.ReasonQaB);
        var flashB = await bookingB.SubmitRequestAsync();
        Assert.Multiple(() =>
        {
            Assert.That(flashB.IsError, Is.True, "Step 3: B's request must be rejected.");
            Assert.That(flashB.Text, Does.Contain(F01TestData.SlotUnavailableMessage), "Step 3: B must be told the time is unavailable.");
        });

        await appointmentsA.OpenAsync();
        await appointmentsA.ReloadAsync();
        var rowsA = Matching(await appointmentsA.GetRowsAsync(), F01TestData.Slot0900, F01TestData.ReasonQaA);

        await appointmentsB.OpenAsync();
        await appointmentsB.ReloadAsync();
        var rowsB = await appointmentsB.GetRowsAsync();

        Assert.Multiple(() =>
        {
            Assert.That(rowsA, Has.Count.EqualTo(1), "Step 4: A retains the slot.");
            Assert.That(rowsA[0].Status, Is.EqualTo(F01TestData.StatusPending), "Step 4: A's appointment is still Pending.");
            Assert.That(rowsB.Where(r => r.Reason == F01TestData.ReasonQaB).ToList(), Is.Empty, "Step 4: no B appointment is created.");
        });

        await bookingB.OpenPickerAsync(DoctorA, DateA);
        Assert.That(await bookingB.IsTimeOfferedAsync(F01TestData.Slot0900), Is.False, "Step 4: 09:00 is absent.");
    }
    //approve immediately basta walk-in
    [Test(Description = "TC-03 Immediately approved walk-in booking")]
    [Property("TestCaseId", "TC-03")]
    [Property("Requirement", "FR-03")]
    public async Task TC03_ImmediatelyApprovedWalkInBooking()
    {
        var (patientA, patientPage) = await CreatePatientSessionAsync("A");
        var clinicPage = await CreateClinicSessionAsync();
        var walkIn = new ClinicBookingInteractions(clinicPage);
        var requests = new ClinicRequestsInteractions(clinicPage);
        var patientAppointments = new PatientAppointmentsInteractions(patientPage);

        await walkIn.OpenAsync();
        await walkIn.FindPatientByEmailAsync(patientA.Email);   
        await walkIn.OpenPickerAsync(patientA.FullName, DoctorA, DateA);
        Assert.That(await walkIn.IsTimeOfferedAsync(F01TestData.Slot1000), Is.True, "Step 1: 10:00 should be offered.");

        await walkIn.SelectTimeAsync(F01TestData.Slot1000);
        await walkIn.EnterReasonAsync(F01TestData.ReasonFollowUp);
        Assert.That(await walkIn.IsApproveNowCheckedAsync(), Is.True, "Step 2: immediate approval is checked by default.");
        var flash = await walkIn.SubmitBookingAsync();
        Assert.Multiple(() =>
        {
            Assert.That(flash.IsError, Is.False, $"Step 2: the booking should be accepted: {flash.Text}");
            Assert.That(flash.Text, Does.Contain(F01TestData.WalkInBookedMessage), "Step 2: confirmation message.");
        });

        await requests.OpenAsync(patientA.FullName);
        await requests.ReloadAsync();
        var clinicRows = (await requests.GetRowsAsync())
            .Where(r => r.Patient == patientA.FullName && r.Doctor == DoctorA && r.Date == DateA
                        && r.Time == F01TestData.Slot1000 && r.Reason == F01TestData.ReasonFollowUp)
            .ToList();

        await patientAppointments.OpenAsync();
        await patientAppointments.ReloadAsync();
        var patientRows = Matching(await patientAppointments.GetRowsAsync(), F01TestData.Slot1000, F01TestData.ReasonFollowUp);

        Assert.Multiple(() =>
        {
            Assert.That(clinicRows, Has.Count.EqualTo(1), "Step 3: exactly one matching booking in Requests.");
            Assert.That(patientRows, Has.Count.EqualTo(1), "Step 3: exactly one matching booking in Patient A's list.");
        });
        Assert.Multiple(() =>
        {
            Assert.That(clinicRows[0].Status, Is.EqualTo(F01TestData.StatusApproved), "Step 3: Requests status.");
            Assert.That(clinicRows[0].HasApproveButton, Is.False, "Step 3: nothing is left to approve.");
            Assert.That(patientRows[0].Status, Is.EqualTo(F01TestData.StatusApproved), "Step 3: patient-side status.");
            Assert.That(patientRows[0].Clinic, Is.EqualTo(TestSettings.ClinicAName), "Step 3: clinic of the booking.");
        });
    }
    //whitespace-only reason
    [Test(Description = "TC-04 Reject whitespace-only visit reason")]
    [Property("TestCaseId", "TC-04")]
    [Property("Requirement", "FR-04")]
    public async Task TC04_RejectWhitespaceOnlyVisitReason()
    {
        var (_, page) = await CreatePatientSessionAsync("A");
        var booking = new PatientBookingInteractions(page);
        var myAppointments = new PatientAppointmentsInteractions(page);

        await booking.OpenPickerAsync(DoctorA, DateA);
        Assert.That(await booking.IsTimeOfferedAsync(F01TestData.Slot0900), Is.True, "Step 1: the slot is available.");
        await booking.SelectTimeAsync(F01TestData.Slot0900);

        var flash = await booking.RequestAppointmentAsync(F01TestData.Slot0900, F01TestData.ReasonThreeSpaces);
        Assert.Multiple(() =>
        {
            Assert.That(flash.IsError, Is.True, "Step 2: the request must be rejected.");
            Assert.That(flash.Text, Does.Contain(F01TestData.ReasonRequiredMessage), "Step 2: validation message.");
        });

        await myAppointments.OpenAsync();
        await myAppointments.ReloadAsync();
        var rows = await myAppointments.GetRowsAsync();
        Assert.That(rows.Where(r => r.Doctor == DoctorA && r.Date == DateA && r.Time == F01TestData.Slot0900).ToList(),
            Is.Empty, "Step 3: no matching appointment exists.");

        await booking.OpenPickerAsync(DoctorA, DateA);
        Assert.That(await booking.IsTimeOfferedAsync(F01TestData.Slot0900), Is.True, "Step 3: 09:00 remains available.");
    }
    //accept 500 character-reason - highest boundary
    [Test(Description = "TC-05 Accept a 500-character reason")]
    [Property("TestCaseId", "TC-05")]
    [Property("Requirement", "FR-05")]
    public async Task TC05_AcceptA500CharacterReason()
    {
        var (_, page) = await CreatePatientSessionAsync("A");
        var booking = new PatientBookingInteractions(page);
        var myAppointments = new PatientAppointmentsInteractions(page);
        var reason = F01TestData.Reason500Characters;

        await booking.OpenPickerAsync(DoctorA, DateA);
        Assert.That(await booking.IsTimeOfferedAsync(F01TestData.Slot0900), Is.True, "Step 1: the slot is available.");
        await booking.SelectTimeAsync(F01TestData.Slot0900);

        await booking.EnterReasonAsync(reason);
        Assert.That(await booking.GetEnteredReasonLengthAsync(), Is.EqualTo(500), "Step 2: all 500 characters are accepted by the form.");
        var flash = await booking.SubmitRequestAsync();
        Assert.That(flash.IsError, Is.False, $"Step 2: the request should be accepted: {flash.Text}");

        await myAppointments.OpenAsync();
        await myAppointments.ReloadAsync();
        var matches = Matching(await myAppointments.GetRowsAsync(), F01TestData.Slot0900, reason);
        Assert.That(matches, Has.Count.EqualTo(1), "Step 3: exactly one matching appointment exists.");
        Assert.Multiple(() =>
        {
            Assert.That(matches[0].Status, Is.EqualTo(F01TestData.StatusPending), "Step 3: status.");
            Assert.That(matches[0].Reason, Is.EqualTo(reason), "Step 3: the stored reason equals all 500 submitted characters.");
            Assert.That(matches[0].Reason.Length, Is.EqualTo(500), "Step 3: stored length.");
        });
    }

    private static List<PatientAppointmentRow> Matching(IEnumerable<PatientAppointmentRow> rows, TimeOnly time, string reason) =>
        rows.Where(r => r.Doctor == DoctorA && r.Date == DateA && r.Time == time && r.Reason == reason).ToList();
}
