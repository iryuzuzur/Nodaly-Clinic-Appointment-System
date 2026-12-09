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

internal class ConsultationRecordManagementTests //usbon func names
{

    [Test(Description = "TC-16 Create recurring weekly availability")]
    [Property("TestCaseId", "TC-16")]
    [Property("Requirement", "FR-16")]
    public async Task TC11_CreateRecurringWeeklyAvailability()
    {
    }

    [Test(Description = "TC-17 Reject overlapping availability")]
    [Property("TestCaseId", "TC-17")]
    [Property("Requirement", "FR-17")]
    public async Task TC12_RejectOverlappingAvailability()
    {
    }

    [Test(Description = "TC-18 Reject equal start and end times")]
    [Property("TestCaseId", "TC-18")]
    [Property("Requirement", "FR-18")]
    public async Task TC13_RejectEqualStartAndEndTimes()
    {
    }

    [Test(Description = "TC-19 Generate only complete appointment slots")]
    [Property("TestCaseId", "TC-19")]
    [Property("Requirement", "FR-19")]
    public async Task TC14_GenerateOnlyCompleteAppointmentSlots()
    {
    }

    [Test(Description = "TC-20 Remove weekly availability")]
    [Property("TestCaseId", "TC-20")]
    [Property("Requirement", "FR-20")]
    public async Task TC15_RemoveWeeklyAvailability()
    {
    }
}

