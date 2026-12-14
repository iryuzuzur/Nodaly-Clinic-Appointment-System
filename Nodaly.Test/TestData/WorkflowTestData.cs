using System;
using System.Collections.Generic;
using System.Text;

namespace Nodaly.AutomatedTests.TestData;

/// <summary>Expected messages of F-02 to F-07, taken from the controllers.</summary>
public static class WorkflowTestData
{
    public const string ApprovedMessage = "Appointment approved";                                  // ClinicController.Approve
    public const string CancelledMessage = "Appointment cancelled";                                // Patient/Clinic Cancel
    public const string RescheduledMessage = "Appointment rescheduled";                            // ClinicController.Reschedule
    public const string OnlyPendingMessage = "Only pending appointments can be approved.";         // TRK-5
    public const string ScheduleAddedMessage = "Availability added";
    public const string ScheduleRemovedMessage = "Schedule removed";
    public const string OverlapMessage = "overlaps an existing active schedule";
    public const string StartBeforeEndMessage = "The start time must be earlier than the end time.";
    public const string RecordSavedMessage = "Consultation record saved";
    public const string DiagnosisRequiredMessage = "Please enter the diagnosis.";
    public const string SaveRecordFirstMessage = "Save the consultation record first.";
    public const string NoRecordsMessage = "You have no consultation records yet.";
    public const string DuplicateEmailMessage = "That email is already registered.";
    public const string PatientAddedMessage = "Patient added";
    public const string PatientUpdatedMessage = "Patient record updated";
}