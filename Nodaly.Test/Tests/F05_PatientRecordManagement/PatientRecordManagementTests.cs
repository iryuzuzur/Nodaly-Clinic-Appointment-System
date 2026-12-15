using Microsoft.Playwright;
using Nodaly.AutomatedTests.Config;
using Nodaly.AutomatedTests.Core;
using Nodaly.AutomatedTests.Interactions;
using Nodaly.AutomatedTests.Models;
using Nodaly.AutomatedTests.TestData;

namespace Nodaly.AutomatedTests.Tests.F05_PatientRecordManagement;

[TestFixture]
[Category("F-05")]
[NonParallelizable]
[Description("F-05 Patient Record Management")]

internal class PatientRecordManagementTests : NodalyTestBase
{
    [Test(Description = "TC-21 Create a patient record")]
    [Property("TestCaseId", "TC-21")]
    [Property("Requirement", "FR-21")]
    public async Task TC21_CreatePatientRecord()
    {
        var clinicPage = await CreateClinicSessionAsync();
        var patients = new ClinicPatientActions(clinicPage);
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var p = new PatientAccount($"QA New Patient {AccountFactory.LettersOnly(suffix)}", $"qa.new.{suffix}@example.test", TestSettings.TestPassword,
            "09123456789", new DateOnly(2000, 1, 15), "Female", "QA Test Address");
        CancelAppointmentsOnTeardown(p);

        await patients.OpenAddFormAsync();
        await patients.FillAddFormAsync(p);
        var flash = await patients.SubmitAddAsync();
        Assert.Multiple(() =>
        {
            Assert.That(flash.IsError, Is.False, $"Step 2: the patient should be created: {flash.Text}");
            Assert.That(flash.Text, Does.Contain(WorkflowTestData.PatientAddedMessage), "Step 2: message.");
        });

        // The list only shows patients with an appointment at this clinic: book one walk-in first.
        var walkIn = new ClinicBookingInteractions(clinicPage);
        await walkIn.OpenAsync();
        await walkIn.FindPatientByEmailAsync(p.Email);
        await walkIn.OpenPickerAsync(p.FullName, DoctorA, DateA);
        await walkIn.SelectTimeAsync(F01TestData.Slot1000);
        await walkIn.EnterReasonAsync("QA onboarding");
        var booked = await walkIn.SubmitBookingAsync();
        Assert.That(booked.IsError, Is.False, $"Setup: walk-in booking failed: {booked.Text}");

        await patients.OpenAsync(p.FullName);
        var rows = (await patients.GetRowsAsync()).Where(r => r.Name == p.FullName).ToList();
        Assert.That(rows, Has.Count.EqualTo(1), "Step 2: exactly one matching patient row appears.");
        Assert.Multiple(() =>
        {
            Assert.That(rows[0].Email, Is.EqualTo(p.Email).IgnoreCase, "Step 2: email.");
            Assert.That(rows[0].Status, Is.EqualTo("Active"), "Step 2: the account is active.");
        });

        await patients.OpenEditAsync(rows[0].Id);
        var values = await patients.GetEditValuesAsync();
        Assert.Multiple(() =>
        {
            Assert.That(values.FullName, Is.EqualTo(p.FullName), "Step 3: name.");
            Assert.That(values.Email, Is.EqualTo(p.Email).IgnoreCase, "Step 3: email.");
            Assert.That(values.Contact, Is.EqualTo(p.ContactNumber), "Step 3: contact number.");
            Assert.That(values.Birthdate, Is.EqualTo(UiFormat.IsoDate(p.Birthdate)), "Step 3: birthdate.");
            Assert.That(values.Sex, Is.EqualTo(p.Sex), "Step 3: sex.");
            Assert.That(values.Address, Is.EqualTo(p.Address), "Step 3: address.");
        });

        // Linked active Patient-role user: the new account can sign in (AuthInteractions throws if it cannot).
        var signInPage = await NewPageAsync();
        Assert.DoesNotThrowAsync(() => new AuthInteractions(signInPage).SignInAsync(p.Email, p.Password),
            "Step 3: a linked, active patient account exists.");
    }

    [Test(Description = "TC-22 Reject duplicate patient email")]
    [Property("TestCaseId", "TC-22")]
    [Property("Requirement", "FR-22")]
    public async Task TC22_RejectDuplicatePatientEmail()
    {
        var (patientA, _) = await CreatePatientSessionAsync("A");
        var clinicPage = await CreateClinicSessionAsync();
        var patients = new ClinicPatientActions(clinicPage);
        var duplicate = new PatientAccount("QA Duplicate " + AccountFactory.LettersOnly(Guid.NewGuid().ToString("N")[..6]),
            patientA.Email.ToUpperInvariant(), TestSettings.TestPassword, "09123456789",
            new DateOnly(2000, 1, 15), "Female", "QA Address");

        await patients.OpenAddFormAsync();
        await patients.FillAddFormAsync(duplicate);

        var flash = await patients.SubmitAddAsync();
        Assert.Multiple(() =>
        {
            Assert.That(flash.IsError, Is.True, "Step 2: the duplicate email must be rejected.");
            Assert.That(flash.Text, Does.Contain(WorkflowTestData.DuplicateEmailMessage), "Step 2: message.");
        });

        await patients.OpenAsync("QA Duplicate");
        Assert.That((await patients.GetRowsAsync()).Where(r => r.Name == duplicate.FullName).ToList(), Is.Empty,
            "Step 3: no duplicate patient is created.");

        var signInPage = await NewPageAsync();
        Assert.DoesNotThrowAsync(() => new AuthInteractions(signInPage).SignInAsync(patientA.Email, patientA.Password),
            "Step 3: the original account is unchanged and can still sign in.");
    }

    [Test(Description = "TC-23 Edit a patient profile")]
    [Property("TestCaseId", "TC-23")]
    [Property("Requirement", "FR-23")]
    public async Task TC23_EditPatientProfile()
    {
        var (patientA, patientPage) = await CreatePatientSessionAsync("A");
        var booking = new PatientBookingInteractions(patientPage);
        await booking.OpenPickerAsync(DoctorA, DateA);
        var requested = await booking.RequestAppointmentAsync(F01TestData.Slot0900, "QA profile edit");
        Assert.That(requested.IsError, Is.False, $"Setup: Patient A needs an appointment to appear in Patients: {requested.Text}");

        var clinicPage = await CreateClinicSessionAsync();
        var patients = new ClinicPatientActions(clinicPage);
        await patients.OpenAsync(patientA.FullName);
        var found = (await patients.GetRowsAsync()).Where(r => r.Name == patientA.FullName).ToList();
        Assert.That(found, Has.Count.EqualTo(1), "Step 1: Patient A is listed once.");
        var patientId = found[0].Id;

        await patients.OpenEditAsync(patientId);
        var original = await patients.GetEditValuesAsync();
        Assert.That(original.Email, Is.EqualTo(patientA.Email).IgnoreCase, "Step 1: the original record is loaded.");

        var newName = "QA Patient A Updated " + AccountFactory.LettersOnly(Guid.NewGuid().ToString("N")[..6]);
        var flash = await patients.SaveEditAsync(newName, "09987654321", "QA Updated Address");
        Assert.Multiple(() =>
        {
            Assert.That(flash.IsError, Is.False, $"Step 2: the update should succeed: {flash.Text}");
            Assert.That(flash.Text, Does.Contain(WorkflowTestData.PatientUpdatedMessage), "Step 2: message.");
        });

        await patients.OpenAsync(newName);
        var updated = (await patients.GetRowsAsync()).Where(r => r.Name == newName).ToList();
        Assert.That(updated, Has.Count.EqualTo(1), "Step 3: exactly one patient has the updated name (no duplicate).");
        Assert.That(updated[0].Id, Is.EqualTo(patientId), "Step 3: same patient ID.");

        await patients.OpenAsync(patientA.FullName);
        Assert.That(await patients.GetRowsAsync(), Is.Empty, "Step 3: the old name no longer matches anyone.");

        await patients.OpenAsync(newName);
        await patients.OpenEditAsync(patientId);
        var after = await patients.GetEditValuesAsync();
        Assert.Multiple(() =>
        {
            Assert.That(after.FullName, Is.EqualTo(newName), "Step 3: name persisted.");
            Assert.That(after.Contact, Is.EqualTo("09987654321"), "Step 3: contact persisted.");
            Assert.That(after.Address, Is.EqualTo("QA Updated Address"), "Step 3: address persisted.");
            Assert.That(after.Email, Is.EqualTo(original.Email), "Step 3: email unchanged.");
            Assert.That(after.Birthdate, Is.EqualTo(original.Birthdate), "Step 3: birthdate unchanged.");
            Assert.That(after.Sex, Is.EqualTo(original.Sex), "Step 3: sex unchanged.");
        });
    }

    /// Patient A with a historical appointment X. X is cancelled BEFORE any deactivation: it frees the slot, still
    /// counts as history (the clinic Patients list scopes by "has any appointment at this clinic"), and the
    /// CancelAppointmentsOnTeardown sign-in is never needed for an inactive account.
    private async Task<(BookedAppointment X, IPage Clinic, int PatientId)> ArrangePatientWithHistoryAsync()
    {
        var clinicPage = await CreateClinicSessionAsync();
        var x = await CreateAppointmentAsync(clinicPage, "A", DateA, F01TestData.Slot0900, "QA deactivate history", approve: true);
        await new PatientAppointmentsInteractions(x.PatientPage).CancelAllActiveAsync();

        var patients = new ClinicPatientActions(clinicPage);
        await patients.OpenAsync(x.Patient.FullName);
        var rows = (await patients.GetRowsAsync()).Where(r => r.Name == x.Patient.FullName).ToList();
        Assert.That(rows, Has.Count.EqualTo(1), "Setup: Patient A is listed once.");
        return (x, clinicPage, rows[0].Id);
    }

    private async Task AssertAccountStateAsync(IPage clinicPage, BookedAppointment x, int patientId, bool expectActive)
    {
        var label = expectActive ? "active" : "inactive";

        var patients = new ClinicPatientActions(clinicPage);
        await patients.OpenAsync(x.Patient.FullName);
        var rows = (await patients.GetRowsAsync()).Where(r => r.Name == x.Patient.FullName).ToList();
        Assert.That(rows, Has.Count.EqualTo(1), "Step 3: the patient remains present, once.");
        Assert.Multiple(() =>
        {
            Assert.That(rows[0].Id, Is.EqualTo(patientId), "Step 3: same patient ID.");
            Assert.That(rows[0].Status, Is.EqualTo(expectActive ? "Active" : "Archived"), $"Step 3: Patients list shows the account as {label}.");
        });

        var walkIn = new ClinicBookingInteractions(clinicPage);
        await walkIn.OpenAsync();
        Assert.That(await walkIn.IsPatientListedAsync(x.Patient.FullName), Is.EqualTo(expectActive),
            $"Step 3: Patient A {(expectActive ? "is" : "is not")} selectable in Book walk-in.");
        var findError = await walkIn.TryFindPatientByEmailAsync(x.Patient.Email);
        if (expectActive) Assert.That(findError, Is.Null, "Step 3: an active patient can be found by email.");
        else Assert.That(findError, Does.Contain("No active patient"), "Step 3: an inactive patient cannot be found.");

        var requests = new ClinicRequestsInteractions(clinicPage);
        await requests.OpenAsync(x.Patient.FullName);
        Assert.That((await requests.GetRowsAsync()).Where(r => r.Id == x.Id).ToList(), Has.Count.EqualTo(1),
            "Step 3: historical X persists once, without duplication.");

        var signIn = await NewPageAsync();
        var attempt = new AuthInteractions(signIn).SignInAsync(x.Patient.Email, x.Patient.Password);
        if (expectActive) Assert.DoesNotThrowAsync(() => attempt, "Step 3: the activated account can sign in.");
        else Assert.That(Assert.CatchAsync(() => attempt)!.Message, Does.Contain("deactivated"), "Step 3: the account is inactive.");
    }

    [Test(Description = "TC-24 Deactivate patient account without deleting history")]
    [Property("TestCaseId", "TC-24")]
    [Property("Requirement", "FR-24")]
    public async Task TC24_DeactivatePatientWithoutDeletingHistory()
    {
        var (x, clinicPage, patientId) = await ArrangePatientWithHistoryAsync();

        // Step 1: patient is active, X exists
        var patients = new ClinicPatientActions(clinicPage);
        await patients.OpenAsync(x.Patient.FullName);
        Assert.That((await patients.GetRowsAsync()).Single(r => r.Name == x.Patient.FullName).Status, Is.EqualTo("Active"), "Step 1: active.");

        // Step 2: Admin deactivates (accepting the confirmation)
        var admin = new AdminUserActions(await CreateAdminSessionAsync());
        OnTeardown(async () => { await admin.ActivateAsync(x.Patient.Email); });
        var flash = await admin.DeactivateAsync(x.Patient.Email);
        Assert.That(flash.IsError, Is.False, $"Step 2: {flash.Text}");
        Assert.That(await admin.GetStatusAsync(x.Patient.Email), Is.EqualTo("Inactive"), "Step 2: Admin list shows Inactive.");

        await AssertAccountStateAsync(clinicPage, x, patientId, expectActive: false);
    }

    [Test(Description = "TC-25 Reactivate deactivated patient account")]
    [Property("TestCaseId", "TC-25")]
    [Property("Requirement", "FR-25")]
    public async Task TC25_ReactivatePatient()
    {
        var (x, clinicPage, patientId) = await ArrangePatientWithHistoryAsync();

        // Precondition (setup): Patient A is inactive
        var admin = new AdminUserActions(await CreateAdminSessionAsync());
        Assert.That((await admin.DeactivateAsync(x.Patient.Email)).IsError, Is.False, "Setup: deactivate Patient A.");

        // Step 1: inactive and unavailable for selection
        await AssertAccountStateAsync(clinicPage, x, patientId, expectActive: false);

        // Step 2: Admin activates (accepting the confirmation)
        var flash = await admin.ActivateAsync(x.Patient.Email);
        Assert.That(flash.IsError, Is.False, $"Step 2: {flash.Text}");
        Assert.That(await admin.GetStatusAsync(x.Patient.Email), Is.EqualTo("Active"), "Step 2: Admin list shows Active.");

        await AssertAccountStateAsync(clinicPage, x, patientId, expectActive: true);
    }
}
