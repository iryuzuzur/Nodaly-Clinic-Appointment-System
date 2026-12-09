using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Nodaly.AutomatedTests.Tests.F03_DoctorScheduleManagement;

[TestFixture]
[Category("F-03")]
[NonParallelizable]
[Description("F-03 Doctor Schedule Management")]

internal class DoctorScheduleManagementTests
{
    [Test(Description = "TC-11 Create recurring weekly availability")]
    [Property("TestCaseId", "TC-11")]
    [Property("Requirement", "FR-11")]
    public async Task TC11_CreateRecurringWeeklyAvailability()
    {
    }

    [Test(Description = "TC-12 Reject overlapping availability")]
    [Property("TestCaseId", "TC-12")]
    [Property("Requirement", "FR-12")]
    public async Task TC12_RejectOverlappingAvailability()
    {
    }

    [Test(Description = "TC-13 Reject equal start and end times")]
    [Property("TestCaseId", "TC-13")]
    [Property("Requirement", "FR-13")]
    public async Task TC13_RejectEqualStartAndEndTimes()
    {
    }

    [Test(Description = "TC-14 Generate only complete appointment slots")]
    [Property("TestCaseId", "TC-14")]
    [Property("Requirement", "FR-14")]
    public async Task TC14_GenerateOnlyCompleteAppointmentSlots()
    {
    }

    [Test(Description = "TC-15 Remove weekly availability")]
    [Property("TestCaseId", "TC-15")]
    [Property("Requirement", "FR-15")]
    public async Task TC15_RemoveWeeklyAvailability()
    {
    }

}

