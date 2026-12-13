using Nodaly.AutomatedTests.Core;
using Nodaly.AutomatedTests.Interactions;
using Nodaly.AutomatedTests.TestData;
using NUnit.Framework;
using System;
using System.Linq;
using System.Threading.Tasks;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace Nodaly.AutomatedTests.Tests.F04_ConsultationRecordManagement;

[TestFixture]
[Category("F-04")]
[NonParallelizable]
[Description("F-04 Consultation Record Management ")]

internal class ConsultationRecordManagementTests : NodalyTestBase
{

    [Test(Description = "TC-16 Create a consultation record")]
    [Property("TestCaseId", "TC-16")]
    [Property("Requirement", "FR-16")]
    public async Task TC16_CreateConsultationRecord()
    {
        var clinicPage = await CreateClinicSessionAsync();
        var x = await CreateAppointmentAsync(clinicPage, "A", DateA, F01TestData.Slot0900, "QA consultation", approve: true);
        var doctorPage = await CreateDoctorSessionAsync();
        var doctor = new DoctorConsultationActions(doctorPage);
        var records = new PatientRecordsActions(x.PatientPage);
        var name = x.Patient.FullName;

        await doctor.OpenAppointmentsAsync();
        await doctor.OpenRecordAsync(name);
        Assert.That(await doctor.GetSubtitleAsync(), Does.Contain($"Appointment #{x.Id}"), "Step 1: the form is associated with X.");

        await doctor.FillRecordAsync(Today, "QA Sample Diagnosis", "QA Sample Notes");
        var flash = await doctor.SaveRecordAsync();
        Assert.Multiple(() =>
        {
            Assert.That(flash.IsError, Is.False, $"Step 2: save should succeed: {flash.Text}");
            Assert.That(flash.Text, Does.Contain(WorkflowTestData.RecordSavedMessage), "Step 2: message.");
        });

        await doctor.OpenAppointmentsAsync();
        Assert.That((await doctor.GetRowAsync(name)).Record, Is.EqualTo("Saved"), "Step 3: one saved record for X.");
        await doctor.OpenRecordAsync(name);
        Assert.Multiple(async () =>
        {
            Assert.That(await doctor.GetDateAsync(), Is.EqualTo(UiFormat.IsoDate(Today)), "Step 3: date.");
            Assert.That(await doctor.GetDiagnosisAsync(), Is.EqualTo("QA Sample Diagnosis"), "Step 3: diagnosis.");
            Assert.That(await doctor.GetNotesAsync(), Is.EqualTo("QA Sample Notes"), "Step 3: treatment notes.");
        });

        await records.OpenAsync();
        var texts = await records.GetRecordTextsAsync();
        Assert.That(texts, Has.Count.EqualTo(1), "Step 3: exactly one record is visible to Patient A.");
        Assert.Multiple(() =>
        {
            Assert.That(texts[0], Does.Contain("QA Sample Diagnosis"), "Step 3: diagnosis visible to the patient.");
            Assert.That(texts[0], Does.Contain("QA Sample Notes"), "Step 3: notes visible to the patient.");
            Assert.That(texts[0], Does.Contain(UiFormat.Date(Today)), "Step 3: date visible to the patient.");
        });
    }

    [Test(Description = "TC-17 Edit consultation notes without duplication")]
    [Property("TestCaseId", "TC-17")]
    [Property("Requirement", "FR-17")]
    public async Task TC17_EditConsultationNotesWithoutDuplication()
    {
        var clinicPage = await CreateClinicSessionAsync();
        var x = await CreateAppointmentAsync(clinicPage, "A", DateA, F01TestData.Slot0900, "QA edit notes", approve: true);
        var doctor = new DoctorConsultationActions(await CreateDoctorSessionAsync());
        var records = new PatientRecordsActions(x.PatientPage);
        var name = x.Patient.FullName;

        // Precondition: existing record R
        var setup = await doctor.WriteRecordAsync(name, Today, "QA Original Diagnosis", "QA Original Notes");
        Assert.That(setup.IsError, Is.False, $"Setup: record R could not be saved: {setup.Text}");

        await doctor.OpenAppointmentsAsync();
        await doctor.OpenRecordAsync(name);
        Assert.That(await doctor.GetNotesAsync(), Is.EqualTo("QA Original Notes"), "Step 1: original notes are loaded.");

        await doctor.FillRecordAsync(Today, "QA Original Diagnosis", "QA Updated Notes");
        var flash = await doctor.SaveRecordAsync();
        Assert.Multiple(() =>
        {
            Assert.That(flash.IsError, Is.False, $"Step 2: update should succeed: {flash.Text}");
            Assert.That(flash.Text, Does.Contain(WorkflowTestData.RecordSavedMessage), "Step 2: message.");
        });

        await doctor.OpenAppointmentsAsync();
        await doctor.OpenRecordAsync(name);
        Assert.Multiple(async () =>
        {
            Assert.That(await doctor.GetDiagnosisAsync(), Is.EqualTo("QA Original Diagnosis"), "Step 3: diagnosis unchanged.");
            Assert.That(await doctor.GetNotesAsync(), Is.EqualTo("QA Updated Notes"), "Step 3: notes updated.");
        });

        await records.OpenAsync();
        var texts = await records.GetRecordTextsAsync();
        Assert.That(texts, Has.Count.EqualTo(1), "Step 3: exactly one record exists for X.");
        Assert.Multiple(() =>
        {
            Assert.That(texts[0], Does.Contain("QA Updated Notes"), "Step 3: updated notes.");
            Assert.That(texts[0], Does.Contain("QA Original Diagnosis"), "Step 3: original diagnosis.");
            Assert.That(texts[0], Does.Not.Contain("QA Original Notes"), "Step 3: old notes replaced.");
        });
    }

    [Test(Description = "TC-18 Reject blank consultation diagnosis")]
    [Property("TestCaseId", "TC-18")]
    [Property("Requirement", "FR-18")]
    public async Task TC18_RejectBlankConsultationDiagnosis()
    {
        var clinicPage = await CreateClinicSessionAsync();
        var x = await CreateAppointmentAsync(clinicPage, "A", DateA, F01TestData.Slot0900, "QA blank diagnosis", approve: true);
        var doctor = new DoctorConsultationActions(await CreateDoctorSessionAsync());
        var records = new PatientRecordsActions(x.PatientPage);
        var name = x.Patient.FullName;

        await doctor.OpenAppointmentsAsync();
        await doctor.OpenRecordAsync(name);
        await doctor.FillRecordAsync(Today, "   ", "QA Notes");

        var flash = await doctor.SaveRecordAsync();
        Assert.Multiple(() =>
        {
            Assert.That(flash.IsError, Is.True, "Step 2: the save must be rejected.");
            Assert.That(flash.Text, Does.Contain(WorkflowTestData.DiagnosisRequiredMessage), "Step 2: message.");
        });

        await doctor.OpenAppointmentsAsync();
        var row = await doctor.GetRowAsync(name);
        Assert.Multiple(() =>
        {
            Assert.That(row.Record, Is.EqualTo("—"), "Step 3: no consultation was created.");
            Assert.That(row.Status, Is.EqualTo(F01TestData.StatusApproved), "Step 3: X remains Approved.");
        });

        await records.OpenAsync();
        Assert.That(await records.GetRecordTextsAsync(), Is.Empty, "Step 3: Patient A has no record.");
    }

    [Test(Description = "TC-19 Require saved record before completion")]
    [Property("TestCaseId", "TC-19")]
    [Property("Requirement", "FR-19")]
    public async Task TC19_RequireSavedRecordBeforeCompletion()
    {
        var patientPage = await NewPageAsync();
        await new AuthInteractions(patientPage).SignInAsync("qa.tc19.patient@qa-nodaly.test", Nodaly.AutomatedTests.Config.TestSettings.TestPassword);
        var doctor = new DoctorConsultationActions(await CreateDoctorSessionAsync());
        const string name = "QA TC19 Patient";

        await doctor.OpenAppointmentsAsync();
        await doctor.OpenRecordAsync(name);
        Assert.That(await doctor.IsCompleteButtonEnabledAsync(), Is.False, "Step 1: Mark as completed is disabled.");

        var rejected = await doctor.SubmitCompleteFormAsync();
        Assert.Multiple(() =>
        {
            Assert.That(rejected.IsError, Is.True, "Step 2: completion must be rejected.");
            Assert.That(rejected.Text, Does.Contain(WorkflowTestData.SaveRecordFirstMessage), "Step 2: message.");
        });

        await doctor.OpenAppointmentsAsync();
        var row = await doctor.GetRowAsync(name);
        Assert.Multiple(() =>
        {
            Assert.That(row.Status, Is.EqualTo(F01TestData.StatusApproved), "Step 2: X remains Approved.");
            Assert.That(row.Record, Is.EqualTo("—"), "Step 2: X has no record.");
        });

        await doctor.OpenRecordAsync(name);
        await doctor.FillRecordAsync(Today, "QA Diagnosis", "QA Treatment");
        var saved = await doctor.SaveRecordAsync();
        Assert.That(saved.IsError, Is.False, $"Step 3: the record should be saved: {saved.Text}");

        await doctor.OpenAppointmentsAsync();
        Assert.That((await doctor.GetRowAsync(name)).Record, Is.EqualTo("Saved"), "Step 3: one consultation record exists.");
        await doctor.OpenRecordAsync(name);
        Assert.That(await doctor.IsCompleteButtonEnabledAsync(), Is.True, "Step 3: the completion action is enabled.");

        var completed = await doctor.ClickCompleteAsync();
        Assert.That(completed.IsError, Is.False, completed.Text);
        await doctor.OpenAppointmentsAsync();
        var final = await doctor.GetRowAsync(name);
        Assert.That(final.Status, Is.EqualTo("Completed"));
        Assert.That(final.Record, Is.EqualTo("Saved"));
        var patient = new PatientAppointmentsInteractions(patientPage);
        await patient.OpenAsync();
        var rows = (await patient.GetRowsAsync()).Where(r => r.Reason == "QA completion rule").ToList();
        Assert.That(rows, Has.Count.EqualTo(1));
        Assert.That(rows[0].Status, Is.EqualTo("Completed"));
    }

    [Test(Description = "TC-20 Restrict records to the owning patient")]
    [Property("TestCaseId", "TC-20")]
    [Property("Requirement", "FR-20")]
    public async Task TC20_RestrictRecordsToOwningPatient()
    {
        var clinicPage = await CreateClinicSessionAsync();
        var x = await CreateAppointmentAsync(clinicPage, "A", DateA, F01TestData.Slot0900, "QA privacy", approve: true);
        var doctor = new DoctorConsultationActions(await CreateDoctorSessionAsync());
        var setup = await doctor.WriteRecordAsync(x.Patient.FullName, Today, "QA-A-PRIVATE", "QA-A-NOTES");
        Assert.That(setup.IsError, Is.False, $"Setup: record for Patient A: {setup.Text}");

        var recordsA = new PatientRecordsActions(x.PatientPage);
        await recordsA.OpenAsync();
        var textsA = await recordsA.GetRecordTextsAsync();
        Assert.That(textsA, Has.Count.EqualTo(1), "Step 1: Patient A sees one record.");
        Assert.Multiple(() =>
        {
            Assert.That(textsA[0], Does.Contain("QA-A-PRIVATE"), "Step 1: A sees the diagnosis.");
            Assert.That(textsA[0], Does.Contain("QA-A-NOTES"), "Step 1: A sees the notes.");
        });

        var (_, pageB) = await CreatePatientSessionAsync("B");
        var recordsB = new PatientRecordsActions(pageB);
        await recordsB.OpenAsync();
        await recordsB.ReloadAsync();
        Assert.That(await recordsB.GetEmptyNoticeAsync(), Does.Contain(WorkflowTestData.NoRecordsMessage), "Step 2: B has no records.");

        var textB = await recordsB.GetPageTextAsync();
        Assert.Multiple(async () =>
        {
            Assert.That(await recordsB.GetRecordTextsAsync(), Is.Empty, "Step 3: B's record list is empty.");
            Assert.That(textB, Does.Not.Contain("QA-A-PRIVATE"), "Step 3: A's diagnosis is absent from B's page.");
            Assert.That(textB, Does.Not.Contain("QA-A-NOTES"), "Step 3: A's notes are absent from B's page.");
        });

        await recordsA.OpenAsync();
        await recordsA.ReloadAsync();
        var again = await recordsA.GetRecordTextsAsync();
        Assert.That(again, Has.Count.EqualTo(1), "Step 3: A still sees the original record.");
        Assert.That(again[0], Does.Contain("QA-A-PRIVATE"), "Step 3: A's diagnosis is unchanged.");
    }
}

