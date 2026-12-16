using System.Data;
using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Nodaly_Clinic_Appointment_System.Data;
using Nodaly_Clinic_Appointment_System.Models.Nodaly;

namespace Nodaly_Clinic_Appointment_System.Helpers
{
    // Patient rescheduling / cancellation requests
    public static class ChangeRequestHelper
    {
        private const string SlotTaken = "That time is not available. Please choose another slot.";
        private const string Conflict = "Someone else updated this at the same time. Please refresh and try again.";

        // True when a save failed because of the database (duplicate key, deadlock, concurrent review)
        public static bool IsDbConflict(Exception ex)
        {
            for (Exception? e = ex; e != null; e = e.InnerException)
                if (e is DbException || e is DbUpdateException) return true;
            return false;
        }

        public static bool IsOpen(Appointment a) =>
            a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved;

        // Adds a notification; the caller's SaveChanges stores it
        public static void Notify(ApplicationDBContext db, int userId, string message,
            string? page = null, int? appointmentId = null)
        {
            db.Notifications.Add(new Notification
            {
                UserId = userId,
                Message = message.Length > 255 ? message[..255] : message,
                Page = page,
                AppointmentId = appointmentId,
                CreatedAt = DateTime.UtcNow
            });
        }

        // 'appt' must be loaded with Doctor.Clinic and already checked to belong to the patient
        public static async Task<(AppointmentRequest? Request, string? Error)> SubmitAsync(ApplicationDBContext db,
            Appointment appt, int patientUserId, AppointmentRequestType type, string? reason,
            DateOnly? date, TimeOnly? time)
        {
            if (!IsOpen(appt)) return (null, "Requests are only allowed for pending or approved appointments.");
            reason = (reason ?? "").Trim();
            if (reason.Length < 5) return (null, "Please give a reason (at least 5 characters).");
            if (reason.Length > 500) return (null, "The reason must be 500 characters or fewer.");
            if (await db.AppointmentRequests.AnyAsync(r => r.AppointmentId == appt.Id && r.Status == RequestStatus.Pending))
                return (null, "This appointment already has a request waiting for review.");

            if (type == AppointmentRequestType.Reschedule)
            {
                if (date == null || time == null) return (null, "Choose the new date and time.");
                if (date == appt.AppointmentDate && time == appt.AppointmentTime)
                    return (null, "That is the current schedule. Choose a different slot.");
                if (!await ScheduleHelper.DoctorIsBookableAsync(db, appt.DoctorId))
                    return (null, "This doctor is no longer accepting bookings. You can request a cancellation instead.");
                var open = await ScheduleHelper.GetOpenSlotsAsync(db, appt.DoctorId, date.Value, appt.Id);
                if (!open.Contains(time.Value)) return (null, SlotTaken);
            }

            var request = new AppointmentRequest
            {
                AppointmentId = appt.Id,
                Type = type,
                Reason = reason,
                OriginalDate = appt.AppointmentDate,
                OriginalTime = appt.AppointmentTime,
                ProposedDate = type == AppointmentRequestType.Reschedule ? date : null,
                ProposedTime = type == AppointmentRequestType.Reschedule ? time : null,
                RequestedByUserId = patientUserId,
                CreatedAt = DateTime.UtcNow
            };
            db.AppointmentRequests.Add(request);
            try
            {
                await db.SaveChangesAsync();   // a unique index also blocks a second pending request
            }
            catch (Exception ex) when (IsDbConflict(ex))
            {
                return (null, "This appointment already has a request waiting for review.");
            }
            return (request, null);
        }

        // Approve or reject, atomically. The clinic may only review its own doctors' appointments.
        public static async Task<(AppointmentRequest? Request, string? Error)> ReviewAsync(ApplicationDBContext db,
            int requestId, int clinicId, int reviewerUserId, bool approve)
        {
            try
            {
                await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
                var r = await db.AppointmentRequests
                    .Include(x => x.Appointment).ThenInclude(a => a.Doctor)
                    .Include(x => x.Appointment).ThenInclude(a => a.Patient)
                    .FirstOrDefaultAsync(x => x.Id == requestId && x.Appointment.Doctor.ClinicId == clinicId);
                if (r == null) return (null, "Request not found.");
                if (r.Status != RequestStatus.Pending) return (null, "That request was already reviewed.");

                var a = r.Appointment;
                var what = r.Type == AppointmentRequestType.Reschedule ? "rescheduling" : "cancellation";
                if (approve)
                {
                    if (!IsOpen(a)) return (null, "The appointment is no longer pending or approved. Reject the request.");

                    if (r.Type == AppointmentRequestType.Reschedule)
                    {
                        if (!await ScheduleHelper.DoctorIsBookableAsync(db, a.DoctorId))
                            return (null, "This doctor can no longer be booked. Reject the request or cancel the appointment.");
                        var open = await ScheduleHelper.GetOpenSlotsAsync(db, a.DoctorId, r.ProposedDate!.Value, a.Id);
                        if (!open.Contains(r.ProposedTime!.Value))
                            return (null, "The proposed slot is no longer free. Reject the request so the patient can choose again.");
                        a.AppointmentDate = r.ProposedDate.Value;
                        a.AppointmentTime = r.ProposedTime.Value;
                    }
                    else
                    {
                        a.Status = AppointmentStatus.Cancelled;
                    }

                    var done = r.Type == AppointmentRequestType.Reschedule ? "rescheduled" : "cancelled";
                    Notify(db, a.Doctor.UserId,
                        $"Appointment with {a.Patient.FullName} {done}: {UiHelper.Date(a.AppointmentDate)}, {UiHelper.Time(a.AppointmentTime)}",
                        "Appointments", a.Id);
                }

                r.Status = approve ? RequestStatus.Approved : RequestStatus.Rejected;
                r.ReviewedByUserId = reviewerUserId;
                r.ReviewedAt = DateTime.UtcNow;
                Notify(db, a.Patient.UserId,
                    $"Your {what} request for appointment #{a.Id} was {(approve ? "approved" : "rejected")}.",
                    "Appointments", a.Id);

                await db.SaveChangesAsync();
                await tx.CommitAsync();
                return (r, null);
            }
            catch (Exception ex) when (IsDbConflict(ex))
            {
                return (null, Conflict);
            }
        }

        // When the clinic or doctor changes an appointment directly, any waiting request is outdated.
        // The caller saves.
        public static async Task<List<AppointmentRequest>> CloseOpenAsync(ApplicationDBContext db,
            Appointment appt, int reviewerUserId, string note)
        {
            var open = await db.AppointmentRequests
                .Where(r => r.AppointmentId == appt.Id && r.Status == RequestStatus.Pending).ToListAsync();
            if (open.Count == 0) return open;

            var patientUserId = await db.Patients.Where(p => p.Id == appt.PatientId).Select(p => p.UserId).FirstAsync();
            foreach (var r in open)
            {
                r.Status = RequestStatus.Rejected;
                r.ReviewNote = note;
                r.ReviewedByUserId = reviewerUserId;
                r.ReviewedAt = DateTime.UtcNow;
                Notify(db, patientUserId,
                    $"Your request for appointment #{appt.Id} was closed: {note}", "Appointments", appt.Id);
            }
            return open;
        }
    }
}
