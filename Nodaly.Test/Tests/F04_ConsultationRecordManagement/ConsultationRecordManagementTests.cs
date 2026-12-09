using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Nodaly.AutomatedTests.Tests.F04_ConsultationRecordManagement;

[TestFixture]
[Category("F-04")]
[NonParallelizable]
[Description("F-04 Consultation Record Management ")]

internal class ConsultationRecordManagementTests 
{

    [Test(Description = "TC-16 Create a consultation record")]
    [Property("TestCaseId", "TC-16")]
    [Property("Requirement", "FR-16")]
    public async Task TC16_CreateConsultationRecord()
    {
    }

    [Test(Description = "TC-17 Edit consultation notes without duplication")]
    [Property("TestCaseId", "TC-17")]
    [Property("Requirement", "FR-17")]
    public async Task TC17_EditConsultationNotesWithoutDuplication()
    {
    }

    [Test(Description = "TC-18 Reject blank consultation diagnosis")]
    [Property("TestCaseId", "TC-18")]
    [Property("Requirement", "FR-18")]
    public async Task TC18_RejectBlankConsultationDiagnosis()
    {
    }

    [Test(Description = "TC-19 Require saved record before completion")]
    [Property("TestCaseId", "TC-19")]
    [Property("Requirement", "FR-19")]
    public async Task TC19_RequireSavedRecordBeforeCompletion()
    {
    }

    [Test(Description = "TC-20 Restrict records to the owning patient")]
    [Property("TestCaseId", "TC-20")]
    [Property("Requirement", "FR-20")]
    public async Task TC20_RestrictRecordsToOwningPatient()
    {
    }
}

