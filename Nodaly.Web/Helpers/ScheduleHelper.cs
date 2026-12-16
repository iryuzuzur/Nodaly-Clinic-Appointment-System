using System.Data;
using Microsoft.EntityFrameworkCore;
using Nodaly_Clinic_Appointment_System.Data;
using Nodaly_Clinic_Appointment_System.Models.Nodaly;

namespace Nodaly_Clinic_Appointment_System.Helpers
{
    // One bookable stretch of a day, already resolved from the doctor's schedules
    public record AvailabilityWindow(TimeOnly Start, TimeOnly End, int SlotMinutes);

    // An existing Pending/Approved appointment that no longer fits the doctor's availability
    public record AffectedAppointment(Appointment Appointment, string Reason);

    // What the schedule forms send in (weekly or one-off availability)
    public record ScheduleInput(string? Type, string? Day, DateOnly? SpecificDate, TimeOnly StartTime, TimeOnly EndTime,
        int SlotMinutes, DateOnly? EffectiveFrom, DateOnly? EffectiveUntil);

    // Slot generation, availability rules and double-booking protection (SRS BR-1, BR-2, APT-7)
    public static class ScheduleHelper
    {
        // Default length offered in the "add availability" form (appsettings: Scheduling:SlotMinutes)
        public const int DefaultSlotMinutes = 30;
        public const int MinSlotMinutes = 5;
        public const int MaxSlotMinutes = 240;

        // ------------------------------------------------------------------
        // Availability rules
        // ------------------------------------------------------------------

        // Rules 1-3: an active date-specific schedule replaces the weekly one for that date;
        // otherwise use the active weekly schedule for the weekday that is inside its effective dates.
        public static List<AvailabilityWindow> WindowsFor(IEnumerable<DoctorSchedule> schedules, DateOnly date)
        {
            var active = schedules.Where(s => s.IsActive).ToList();

            var chosen = active.Where(s => s.SpecificDate == date).ToList();
            if (chosen.Count == 0)
            {
                chosen = active.Where(s => s.SpecificDate == null
                                           && s.DayOfWeek == date.DayOfWeek
                                           && (s.EffectiveFrom == null || s.EffectiveFrom <= date)
                                           && (s.EffectiveUntil == null || s.EffectiveUntil >= date)).ToList();
            }

            return chosen.OrderBy(s => s.StartTime)
                .Select(s => new AvailabilityWindow(s.StartTime, s.EndTime,
                    Math.Max(MinSlotMinutes, s.SlotDurationMinutes)))
                .ToList();
        }

        private static bool Overlaps(TimeSpan aStart, TimeSpan aEnd, TimeSpan bStart, TimeSpan bEnd)
            => aStart < bEnd && aEnd > bStart;

        // Appointments store only a start time, so the end is start + the slot length of the window it sits in
        private static int? DurationAt(List<AvailabilityWindow> windows, TimeOnly time)
            => windows.FirstOrDefault(w => w.Start <= time && time < w.End)?.SlotMinutes;

        // Free start times for a doctor on a date (rules 4-6): inside the applicable availability,
        // clear of blocked periods, clear of Pending/Approved appointments, and not in the past.
        public static async Task<List<TimeOnly>> GetOpenSlotsAsync(ApplicationDBContext db, int doctorId,
            DateOnly date, int? excludeAppointmentId = null)
        {
            var schedules = await db.DoctorSchedules
                .Where(s => s.DoctorId == doctorId && s.IsActive).ToListAsync();
            var windows = WindowsFor(schedules, date);
            if (windows.Count == 0) return new List<TimeOnly>();

            var blocks = await db.DoctorScheduleBlocks
                .Where(b => b.DoctorId == doctorId && b.BlockDate == date).ToListAsync();

            var booked = await db.Appointments
                .Where(a => a.DoctorId == doctorId
                            && a.AppointmentDate == date
                            && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved)
                            && (excludeAppointmentId == null || a.Id != excludeAppointmentId))
                .Select(a => a.AppointmentTime)
                .ToListAsync();

            return BuildOpenSlots(windows, blocks, booked, date, DateTime.Now);
        }

        // The pure part of slot generation (no database), so the rules are easy to test.
        public static List<TimeOnly> BuildOpenSlots(List<AvailabilityWindow> windows, IEnumerable<DoctorScheduleBlock> blocks,
            IEnumerable<TimeOnly> booked, DateOnly date, DateTime now)
        {
            var blockList = blocks.ToList();
            var bookedList = booked.ToList();
            var today = DateOnly.FromDateTime(now);
            var nowTime = TimeOnly.FromDateTime(now);

            var slots = new List<TimeOnly>();
            foreach (var w in windows)
            {
                var step = TimeSpan.FromMinutes(w.SlotMinutes);
                var windowEnd = w.End.ToTimeSpan();

                // An existing appointment occupies [start, start + slot length of the window it is in]
                var taken = bookedList.Select(bt =>
                {
                    var start = bt.ToTimeSpan();
                    return (Start: start, End: start + TimeSpan.FromMinutes(DurationAt(windows, bt) ?? w.SlotMinutes));
                }).ToList();

                // A slot must fit completely inside the window
                for (var t = w.Start.ToTimeSpan(); t + step <= windowEnd; t += step)
                {
                    var end = t + step;
                    if (blockList.Any(b => Overlaps(t, end, b.StartTime.ToTimeSpan(), b.EndTime.ToTimeSpan()))) continue;
                    if (taken.Any(x => Overlaps(t, end, x.Start, x.End))) continue;

                    var slot = TimeOnly.FromTimeSpan(t);
                    if (date > today || (date == today && slot > nowTime)) slots.Add(slot);
                }
            }

            return slots.Distinct().OrderBy(x => x).ToList();
        }

        // Rule 7: schedule changes never cancel or move appointments. This lists the upcoming
        // Pending/Approved ones that no longer fit, so staff can review or reschedule them.
        public static async Task<List<AffectedAppointment>> GetAffectedAppointmentsAsync(ApplicationDBContext db, int doctorId)
        {
            var today = DateOnly.FromDateTime(DateTime.Now);

            var appts = await db.Appointments.Include(a => a.Patient).Include(a => a.Doctor)
                .Where(a => a.DoctorId == doctorId
                            && a.AppointmentDate >= today
                            && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved))
                .OrderBy(a => a.AppointmentDate).ThenBy(a => a.AppointmentTime)
                .ToListAsync();
            if (appts.Count == 0) return new List<AffectedAppointment>();

            var schedules = await db.DoctorSchedules.Where(s => s.DoctorId == doctorId && s.IsActive).ToListAsync();
            var blocks = await db.DoctorScheduleBlocks.Where(b => b.DoctorId == doctorId && b.BlockDate >= today).ToListAsync();

            var result = new List<AffectedAppointment>();
            foreach (var a in appts)
            {
                var windows = WindowsFor(schedules, a.AppointmentDate);
                var window = windows.FirstOrDefault(w => w.Start <= a.AppointmentTime
                                                         && a.AppointmentTime.ToTimeSpan() + TimeSpan.FromMinutes(w.SlotMinutes) <= w.End.ToTimeSpan());
                if (window == null)
                {
                    result.Add(new AffectedAppointment(a, windows.Count == 0
                        ? "The doctor has no availability on this date"
                        : "Outside the doctor's available hours"));
                    continue;
                }

                var start = a.AppointmentTime.ToTimeSpan();
                var end = start + TimeSpan.FromMinutes(window.SlotMinutes);
                var block = blocks.FirstOrDefault(b => b.BlockDate == a.AppointmentDate
                                                       && Overlaps(start, end, b.StartTime.ToTimeSpan(), b.EndTime.ToTimeSpan()));
                if (block != null)
                    result.Add(new AffectedAppointment(a, string.IsNullOrWhiteSpace(block.Reason)
                        ? "The doctor is unavailable during this time"
                        : $"The doctor is unavailable: {block.Reason}"));
            }
            return result;
        }

        // Sentence added to a success message after a change that can reduce availability
        public static async Task<string> AffectedNoteAsync(ApplicationDBContext db, int doctorId)
        {
            var n = (await GetAffectedAppointmentsAsync(db, doctorId)).Count;
            return n == 0 ? "" : $" {n} existing appointment(s) no longer fit this doctor's availability and need review.";
        }

        // What a patient or clinic staff member sees while choosing a time: the doctor's active schedules
        // that still matter (weekly ones not yet expired, one-off dates not yet past) and upcoming blocked periods.
        public static async Task<(List<DoctorSchedule> Schedules, List<DoctorScheduleBlock> Blocks)> GetPublicViewAsync(
            ApplicationDBContext db, int doctorId)
        {
            var today = DateOnly.FromDateTime(DateTime.Now);
            var schedules = (await db.DoctorSchedules.Where(s => s.DoctorId == doctorId && s.IsActive).ToListAsync())
                .Where(s => s.SpecificDate != null ? s.SpecificDate >= today
                                                   : s.EffectiveUntil == null || s.EffectiveUntil >= today)
                .OrderBy(s => UiHelper.DayOrder(s.DayOfWeek)).ThenBy(s => s.SpecificDate).ThenBy(s => s.StartTime)
                .ToList();
            var blocks = await db.DoctorScheduleBlocks
                .Where(b => b.DoctorId == doctorId && b.BlockDate >= today)
                .OrderBy(b => b.BlockDate).ThenBy(b => b.StartTime).ToListAsync();
            return (schedules, blocks);
        }

        // ------------------------------------------------------------------
        // Managing schedules and blocks (shared by Clinic and Admin)
        // ------------------------------------------------------------------

        private static bool RangesOverlap(DateOnly? aFrom, DateOnly? aUntil, DateOnly? bFrom, DateOnly? bUntil)
            => (aFrom ?? DateOnly.MinValue) <= (bUntil ?? DateOnly.MaxValue)
               && (bFrom ?? DateOnly.MinValue) <= (aUntil ?? DateOnly.MaxValue);

        // Two active schedules of one doctor may not overlap on the same date.
        // A date-specific schedule does not conflict with a weekly one, because it replaces it.
        private static bool Conflicts(DoctorSchedule a, DoctorSchedule b)
        {
            if (a.StartTime >= b.EndTime || a.EndTime <= b.StartTime) return false;
            if (a.SpecificDate != null || b.SpecificDate != null)
                return a.SpecificDate != null && b.SpecificDate != null && a.SpecificDate == b.SpecificDate;
            return a.DayOfWeek == b.DayOfWeek
                   && RangesOverlap(a.EffectiveFrom, a.EffectiveUntil, b.EffectiveFrom, b.EffectiveUntil);
        }

        private static string Describe(DoctorSchedule s) => s.SpecificDate != null
            ? $"{UiHelper.Date(s.SpecificDate.Value)} {UiHelper.Range(s.StartTime, s.EndTime)}"
            : $"{s.DayOfWeek} {UiHelper.Range(s.StartTime, s.EndTime)}";

        public static async Task<(DoctorSchedule? Schedule, string? Error)> AddScheduleAsync(
            ApplicationDBContext db, int doctorId, ScheduleInput input)
        {
            var today = DateOnly.FromDateTime(DateTime.Now);
            var dateSpecific = input.Type == "date";

            if (input.StartTime >= input.EndTime)
                return (null, "The start time must be earlier than the end time.");
            if (input.SlotMinutes < MinSlotMinutes || input.SlotMinutes > MaxSlotMinutes)
                return (null, $"The slot length must be between {MinSlotMinutes} and {MaxSlotMinutes} minutes.");
            if (input.SlotMinutes > (input.EndTime - input.StartTime).TotalMinutes)
                return (null, "The slot length is longer than the availability window.");

            var schedule = new DoctorSchedule
            {
                DoctorId = doctorId,
                StartTime = input.StartTime,
                EndTime = input.EndTime,
                SlotDurationMinutes = input.SlotMinutes,
                IsActive = true
            };

            if (dateSpecific)
            {
                if (input.SpecificDate == null) return (null, "Please choose the date.");
                if (input.SpecificDate < today) return (null, "The date cannot be in the past.");
                schedule.SpecificDate = input.SpecificDate;
            }
            else
            {
                if (!Enum.TryParse<DayOfWeek>(input.Day, out var dow) || !Enum.IsDefined(dow))
                    return (null, "Please choose a day.");
                if (input.EffectiveFrom != null && input.EffectiveUntil != null && input.EffectiveUntil < input.EffectiveFrom)
                    return (null, "The end of the effective period cannot be before its start.");
                schedule.DayOfWeek = dow;
                schedule.EffectiveFrom = input.EffectiveFrom;
                schedule.EffectiveUntil = input.EffectiveUntil;
            }

            var others = await db.DoctorSchedules.Where(s => s.DoctorId == doctorId && s.IsActive).ToListAsync();
            var clash = others.FirstOrDefault(o => Conflicts(schedule, o));
            if (clash != null)
                return (null, $"That overlaps an existing active schedule ({Describe(clash)}).");

            db.DoctorSchedules.Add(schedule);
            await db.SaveChangesAsync();
            return (schedule, null);
        }

        // Switching a schedule back on must not create an overlap either
        public static async Task<string?> SetActiveAsync(ApplicationDBContext db, DoctorSchedule schedule, bool active)
        {
            if (active)
            {
                var others = await db.DoctorSchedules
                    .Where(s => s.DoctorId == schedule.DoctorId && s.IsActive && s.Id != schedule.Id).ToListAsync();
                var clash = others.FirstOrDefault(o => Conflicts(schedule, o));
                if (clash != null)
                    return $"It overlaps another active schedule ({Describe(clash)}). Turn that one off first.";
            }
            schedule.IsActive = active;
            await db.SaveChangesAsync();
            return null;
        }

        public static async Task<(DoctorScheduleBlock? Block, string? Error)> AddBlockAsync(
            ApplicationDBContext db, int doctorId, DateOnly date, TimeOnly start, TimeOnly end, string? reason, bool allDay)
        {
            if (date < DateOnly.FromDateTime(DateTime.Now)) return (null, "The date cannot be in the past.");
            if (allDay) { start = new TimeOnly(0, 0); end = new TimeOnly(23, 59); }
            if (start >= end) return (null, "The start time must be earlier than the end time.");

            reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
            if (reason != null && reason.Length > 255) return (null, "The reason must be 255 characters or fewer.");

            var sameDay = await db.DoctorScheduleBlocks
                .Where(b => b.DoctorId == doctorId && b.BlockDate == date).ToListAsync();
            if (sameDay.Any(b => start < b.EndTime && end > b.StartTime))
                return (null, "That overlaps a period already blocked on this date.");

            var block = new DoctorScheduleBlock
            {
                DoctorId = doctorId,
                BlockDate = date,
                StartTime = start,
                EndTime = end,
                Reason = reason,
                CreatedAt = DateTime.UtcNow
            };
            db.DoctorScheduleBlocks.Add(block);
            await db.SaveChangesAsync();
            return (block, null);
        }

        // ------------------------------------------------------------------
        // Booking
        // ------------------------------------------------------------------

        public static async Task<bool> DoctorIsBookableAsync(ApplicationDBContext db, int doctorId)
            => await db.Doctors.AnyAsync(d => d.Id == doctorId
                && d.ApprovalStatus == DoctorApprovalStatus.Approved
                && d.User.IsActive
                && d.Clinic.ApplicationStatus == ClinicApplicationStatus.Approved);

        // Creates the appointment inside a serializable transaction so two people cannot take the same slot.
        // approvedByClinicId != null creates it already Approved (walk-ins booked by clinic staff).
        public static async Task<(Appointment? Appointment, string? Error)> BookAsync(ApplicationDBContext db,
            int patientId, int doctorId, DateOnly date, TimeOnly time, string? reason,
            int? approvedByClinicId = null)
        {
            reason = (reason ?? "").Trim();
            if (reason.Length == 0) return (null, "Please enter the reason for the visit.");
            if (reason.Length > 500) return (null, "The reason must be 500 characters or fewer.");
            if (!await DoctorIsBookableAsync(db, doctorId)) return (null, "That doctor is not available for booking.");

            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            var open = await GetOpenSlotsAsync(db, doctorId, date);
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
            DateOnly date, TimeOnly time)
        {
            if (!await db.Doctors.AnyAsync(d => d.Id == appt.DoctorId && d.ApprovalStatus == DoctorApprovalStatus.Approved))
                return "That doctor is no longer affiliated with the clinic. Cancel the appointment instead.";

            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            var open = await GetOpenSlotsAsync(db, appt.DoctorId, date, appt.Id);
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
