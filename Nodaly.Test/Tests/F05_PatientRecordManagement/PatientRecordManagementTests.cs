using System;
using System.Collections.Generic;
using System.Text;

namespace Nodaly.AutomatedTests.Tests.F05_PatientRecordManagement;

[TestFixture]
[Category("F-05")]
[NonParallelizable]
[Description("F-05 Patient Record Management")]

internal class PatientRecordManagementTests
{
    [Test(Description = "TC-21 Create a patient record")]
    [Property("TestCaseId", "TC-21")]
    [Property("Requirement", "FR-21")]
    public async Task TC21_CreatePatientRecord()
    {
    }

    [Test(Description = "TC-22 Reject duplicate patient email")]
    [Property("TestCaseId", "TC-22")]
    [Property("Requirement", "FR-22")]
    public async Task TC22_RejectDuplicatePatientEmail()
    {
    }

    [Test(Description = "TC-23 Edit a patient profile")]
    [Property("TestCaseId", "TC-23")]
    [Property("Requirement", "FR-23")]
    public async Task TC23_EditPatientProfile()
    {
    }

    [Test(Description = "TC-24 Archive patient without deleting history")]
    [Property("TestCaseId", "TC-24")]
    [Property("Requirement", "FR-24")]
    public async Task TC24_ArchivePatientWithoutDeletingHistory()
    {
    }

    [Test(Description = "TC-25 Reactivate archived patient")]
    [Property("TestCaseId", "TC-25")]
    [Property("Requirement", "FR-25")]
    public async Task TC25_ReactivateArchivedPatient()
    {
    }
}
