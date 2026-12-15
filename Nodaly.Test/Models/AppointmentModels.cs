using System;

namespace Nodaly.AutomatedTests.Models;

/// <summary>Success (.msg-ok) or error (.msg-err) banner shown after a form post.</summary>
public sealed record FlashMessage(bool IsError, string Text);

/// <summary>One row of Patient ▸ My Appointments.</summary>
public sealed record PatientAppointmentRow(
    DateOnly? Date,
    TimeOnly? Time,
    string DateText,
    string TimeText,
    string Doctor,
    string Clinic,
    string Reason,
    string Status);

/// <summary>One row of Clinic ▸ Appointment Requests.</summary>
public sealed record ClinicAppointmentRow(
    int Id,
    DateOnly? Date,
    TimeOnly? Time,
    string Patient,
    string Doctor,
    string Reason,
    string Status,
    bool HasApproveButton);
