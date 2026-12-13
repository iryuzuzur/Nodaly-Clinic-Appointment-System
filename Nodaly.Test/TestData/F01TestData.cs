using System;

namespace Nodaly.AutomatedTests.TestData;

/// <summary>Test data and expected messages of F-01 – Appointment Booking (Test Plan sections 7.1 and 8).</summary>
public static class F01TestData
{
    public static readonly TimeOnly Slot0900 = new(9, 0);
    public static readonly TimeOnly Slot1000 = new(10, 0);

    // Reasons (test data of TC-01 … TC-05)
    public const string ReasonGeneralCheckup = "General checkup";   // TC-01
    public const string ReasonQaA = "QA-A";                          // TC-02
    public const string ReasonQaB = "QA-B";                          // TC-02
    public const string ReasonFollowUp = "Follow-up";                // TC-03
    public const string ReasonThreeSpaces = "   ";                   // TC-04
    public static readonly string Reason500Characters = new('A', 500); // TC-05

    // Statuses as rendered by the application
    public const string StatusPending = "Pending";
    public const string StatusApproved = "Approved";

    // Messages taken from the controllers / ScheduleHelper
    public const string RequestSentMessage = "Request sent";                                   // PatientController.RequestAppointment
    public const string WalkInBookedMessage = "Appointment booked";                            // ClinicController.Book
    public const string ReasonRequiredMessage = "Please enter the reason for the visit.";      // ScheduleHelper.BookAsync
    public const string SlotUnavailableMessage = "That time is not available";                 // ScheduleHelper.BookAsync
}
