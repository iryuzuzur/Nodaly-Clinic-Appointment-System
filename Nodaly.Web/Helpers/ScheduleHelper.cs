using System.Data;
using Microsoft.EntityFrameworkCore;
using Nodaly_Clinic_Appointment_System.Data;
using Nodaly_Clinic_Appointment_System.Models.Nodaly;

namespace Nodaly_Clinic_Appointment_System.Helpers
{
    // Slot generation and double-booking protection (SRS BR-1, BR-2, APT-7)
    public static class ScheduleHelper
    {
        public const int DefaultSlotMinutes = 30;

        // Free start times for a doctor on a date: inside the weekly schedule, not already
        // taken by a Pending/Approved appointment, and not in the past.
        public static async Task<List<TimeOnly>> GetOpenSlotsAsync(ApplicationDBContext db, int doctorId,
            DateOnly date, int slotMinutes, int? excludeAppointmentId = null)
        {
            var day = date.DayOfWeek;
            var windows = await db.DoctorSchedules
                .Where(s => s.DoctorId == doctorId && s.DayOfWeek == day)
                .OrderBy(s => s.StartTime)
                .ToListAsync();

            var taken = await db.Appointments
                .Where(a => a.DoctorId == doctorId
                            && a.AppointmentDate == date
                            && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved)
                            && (excludeAppointmentId == null || a.Id != excludeAppointmentId))
                .Select(a => a.AppointmentTime)
                .ToListAsync();

            var step = TimeSpan.FromMinutes(Math.Max(5, slotMinutes));
            var slots = new List<TimeOnly>();
            foreach (var w in windows)
            {
                var t = w.StartTime;
                // t.Add(step) > t guards against wrapping past midnight
                while (t.Add(step) > t && t.Add(step) <= w.EndTime)
                {
                    slots.Add(t);
                    t = t.Add(step);
                }
            }

            var now = DateTime.Now;
            var today = DateOnly.FromDateTime(now);
            var nowTime = TimeOnly.FromDateTime(now);

            return slots
                .Where(s => !taken.Contains(s) && (date > today || (date == today && s > nowTime)))
                .Distinct()
                .OrderBy(s => s)
                .ToList();
        }

        public static async Task<bool> DoctorIsBookableAsync(ApplicationDBContext db, int doctorId)
            => await db.Doctors.AnyAsync(d => d.Id == doctorId
                && d.ApprovalStatus == DoctorApprovalStatus.Approved
                && d.User.IsActive
                && d.Clinic.ApplicationStatus == ClinicApplicationStatus.Approved);

        // Creates the appointment inside a serializable transaction so two people cannot take the same slot.
        // approvedByClinicId != null creates it already Approved (walk-ins booked by clinic staff).
        public static async Task<(Appointment? Appointment, string? Error)> BookAsync(ApplicationDBContext db,
            int patientId, int doctorId, DateOnly date, TimeOnly time, string? reason, int slotMinutes,
            int? approvedByClinicId = null)
        {
            reason = (reason ?? "").Trim();
            if (reason.Length == 0) return (null, "Please enter the reason for the visit.");
            if (reason.Length > 500) return (null, "The reason must be 500 characters or fewer.");
            if (!await DoctorIsBookableAsync(db, doctorId)) return (null, "That doctor is not available for booking.");

            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            var open = await GetOpenSlotsAsync(db, doctorId, date, slotMinutes);
            if (!open.Contains(time))
                return (null, "That time is not available. Please choose another slot.");

            var appt = new Appointment
            {
                PatientId = patientId,
                DoctorId = doctorId,
                AppointmentDate = date,
                AppointmentTime = time,
                Reason = reason,
                Status = approvedByClinicId != null ? AppointmentStatus.Approved : AppointmentStatus.Pending,
                ApprovedByClinicId = approvedByClinicId,
                CreatedAt = DateTime.UtcNow
            };
            db.Appointments.Add(appt);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return (appt, null);
        }

        public static async Task<string?> RescheduleAsync(ApplicationDBContext db, Appointment appt,
            DateOnly date, TimeOnly time, int slotMinutes)
        {
            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            var open = await GetOpenSlotsAsync(db, appt.DoctorId, date, slotMinutes, appt.Id);
            if (!open.Contains(time))
                return "That time is not available. Please choose another slot.";

            appt.AppointmentDate = date;
            appt.AppointmentTime = time;
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return null;
        }
    }
}
