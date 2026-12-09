using Nodaly.AutomatedTests.Config;
using Nodaly.AutomatedTests.Core;
using Nodaly.AutomatedTests.Interactions;
using Nodaly.AutomatedTests.TestData;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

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
    }

    [Test(Description = "TC-07 Cancel an approved appointment as patient")]
    [Property("TestCaseId", "TC-07")]
    [Property("Requirement", "FR-07")]
    public async Task TC07_CancelApprovedAppointmentAsPatient()
    {
    }

    [Test(Description = "TC-08 Reschedule an approved appointment")]
    [Property("TestCaseId", "TC-08")]
    [Property("Requirement", "FR-08")]
    public async Task TC08_RescheduleApprovedAppointment()
    {
    }

    [Test(Description = "TC-09 Reject rescheduling into a newly occupied slot")]
    [Property("TestCaseId", "TC-09")]
    [Property("Requirement", "FR-09")]
    public async Task TC09_RejectReschedulingIntoNewlyOccupiedSlot()
    {
    }

    [Test(Description = "TC-10 Reject approval of a cancelled appointment")]
    [Property("TestCaseId", "TC-10")]
    [Property("Requirement", "FR-10")]
    public async Task TC10_RejectApprovalOfACancelledAppointment()
    {
    }
}

