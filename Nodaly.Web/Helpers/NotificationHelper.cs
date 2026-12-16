using Microsoft.EntityFrameworkCore;
using Nodaly_Clinic_Appointment_System.Data;
using Nodaly_Clinic_Appointment_System.Models.Nodaly;
using Nodaly_Clinic_Appointment_System.Models.ViewModels;

namespace Nodaly_Clinic_Appointment_System.Helpers
{
    // Builds the notifications for the signed-in user. Used by the Notifications pages and the red dot.
    // Pending actions come from the current data. Updates come from ActivityLogs (last 30 days),
    // and "seen" is remembered in a cookie, so no database change is needed.
    public static class NotificationHelper
    {
        private static string CookieName(int userId) => $"nodaly_notif_seen_{userId}";

        public static DateTime LastSeen(HttpRequest request, int userId) =>
            long.TryParse(request.Cookies[CookieName(userId)], out var ticks)
            && ticks >= 0 && ticks <= DateTime.MaxValue.Ticks
                ? new DateTime(ticks, DateTimeKind.Utc)
                : DateTime.MinValue;

        public static void MarkSeen(HttpResponse response, int userId) =>
            response.Cookies.Append(CookieName(userId), DateTime.UtcNow.Ticks.ToString(), new CookieOptions
            {
                Expires = DateTimeOffset.UtcNow.AddYears(1),
                HttpOnly = true,
                IsEssential = true,
                SameSite = SameSiteMode.Lax
            });

        public static async Task<NotificationsViewModel> BuildAsync(
            ApplicationDBContext db, string role, int userId, DateTime lastSeen)
        {
            var model = new NotificationsViewModel();
            var today = DateOnly.FromDateTime(DateTime.Now);
            IQueryable<Appointment>? mine = null;

            if (role == "Admin")
            {
                model.PendingClinics = await db.Clinics
                    .Where(c => c.ApplicationStatus == ClinicApplicationStatus.Pending)
                    .OrderBy(c => c.DateApplied).ToListAsync();
                model.EmailRequests = await db.EmailChangeRequests
                    .Include(r => r.User).ThenInclude(u => u.Patient)
                    .Include(r => r.User).ThenInclude(u => u.Doctor)
                    .Include(r => r.User).ThenInclude(u => u.Clinic)
                    .Where(r => r.Status == RequestStatus.Pending
                                && (r.ClinicStatus == null || r.ClinicStatus == RequestStatus.Approved))
                    .OrderBy(r => r.CreatedAt).ToListAsync();
            }
            else if (role == "Clinic")
            {
                var clinic = await db.Clinics.FirstOrDefaultAsync(c => c.UserId == userId
                    && c.ApplicationStatus == ClinicApplicationStatus.Approved);
                if (clinic == null) return model;

                mine = db.Appointments.Where(a => a.Doctor.ClinicId == clinic.Id);
                var doctors = db.Doctors.Where(d => d.ClinicId == clinic.Id);

                model.PendingDoctors = await doctors.Where(d => d.ApprovalStatus == DoctorApprovalStatus.Pending)
                    .OrderBy(d => d.FullName).ToListAsync();
                model.PendingRequests = await mine.Include(a => a.Patient).Include(a => a.Doctor)
                    .Where(a => a.Status == AppointmentStatus.Pending)
                    .OrderBy(a => a.AppointmentDate).ThenBy(a => a.AppointmentTime).ToListAsync();
                model.ChangeRequests = await db.AppointmentRequests
                    .Include(r => r.Appointment).ThenInclude(a => a.Patient)
                    .Where(r => r.Status == RequestStatus.Pending && r.Appointment.Doctor.ClinicId == clinic.Id)
                    .OrderBy(r => r.CreatedAt).ToListAsync();
                model.EmailRequests = await db.EmailChangeRequests
                    .Include(r => r.User).ThenInclude(u => u.Doctor)
                    .Where(r => r.ClinicId == clinic.Id && r.Status == RequestStatus.Pending
                                && r.ClinicStatus == RequestStatus.Pending)
                    .OrderBy(r => r.CreatedAt).ToListAsync();
                model.RemovedDoctorAppointments = await mine.Include(a => a.Patient).Include(a => a.Doctor)
                    .Where(a => a.Doctor.ApprovalStatus == DoctorApprovalStatus.Removed && a.AppointmentDate >= today
                                && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved))
                    .OrderBy(a => a.AppointmentDate).ThenBy(a => a.AppointmentTime).ToListAsync();

                model.NoSchedule = await doctors
                    .Where(d => d.ApprovalStatus == DoctorApprovalStatus.Approved && !d.Schedules.Any(s => s.IsActive))
                    .ToListAsync();

                var approved = await doctors.Where(d => d.ApprovalStatus == DoctorApprovalStatus.Approved).ToListAsync();
                foreach (var doc in approved)
                {
                    var n = (await ScheduleHelper.GetAffectedAppointmentsAsync(db, doc.Id)).Count;
                    if (n > 0) model.ScheduleConflicts.Add((doc, n));
                }
            }
            else if (role == "Doctor")
            {
                var doctor = await db.Doctors.FirstOrDefaultAsync(d => d.UserId == userId
                    && d.ApprovalStatus == DoctorApprovalStatus.Approved);
                if (doctor == null) return model;

                mine = db.Appointments.Where(a => a.DoctorId == doctor.Id);
                model.OverdueRecords = await mine.Include(a => a.Patient)
                    .Where(a => a.Status == AppointmentStatus.Approved && a.AppointmentDate < today && a.Consultation == null)
                    .OrderBy(a => a.AppointmentDate).ToListAsync();
            }
            else if (role == "Patient")
            {
                mine = db.Appointments.Where(a => a.Patient.UserId == userId);
            }

            if (mine != null)
                model.Updates = await UpdatesAsync(db, mine, role, userId, lastSeen);

            // Direct messages (request decisions, email changes, removals), only ever the signed-in user's
            var cutoff = DateTime.UtcNow.AddDays(-30);
            var direct = await db.Notifications.Where(n => n.UserId == userId && n.CreatedAt >= cutoff)
                .OrderByDescending(n => n.CreatedAt).Take(20).ToListAsync();
            model.Updates = model.Updates
                .Concat(direct.Select(n => new NotificationUpdate(n.Message, "", n.AppointmentId, n.CreatedAt,
                    n.CreatedAt > lastSeen, n.Page)))
                .OrderByDescending(u => u.ActionTime).Take(30).ToList();

            return model;
        }

        // Changes other people made to this user's appointments
        private static async Task<List<NotificationUpdate>> UpdatesAsync(
            ApplicationDBContext db, IQueryable<Appointment> mine, string role, int userId, DateTime lastSeen)
        {
            var since = DateTime.UtcNow.AddDays(-30);
            var ids = mine.Select(a => a.Id);

            var query = db.ActivityLogs.Where(l => l.TableName == "Appointments" && l.RecordId != null
                && ids.Contains(l.RecordId.Value) && l.UserId != userId && l.ActionTime >= since);

            // Open requests are already listed under pending actions for the clinic
            if (role == "Clinic")
                query = query.Where(l => !l.Action.StartsWith("Requested"));

            var logs = await query.OrderByDescending(l => l.ActionTime).Take(20).ToListAsync();
            var apptIds = logs.Select(l => l.RecordId!.Value).Distinct().ToList();
            var appts = await mine.Include(a => a.Patient).Include(a => a.Doctor)
                .Where(a => apptIds.Contains(a.Id)).ToDictionaryAsync(a => a.Id);

            return logs.Where(l => appts.ContainsKey(l.RecordId!.Value)).Select(l =>
            {
                var a = appts[l.RecordId!.Value];
                var who = role == "Patient" ? a.Doctor.FullName
                        : role == "Doctor" ? a.Patient.FullName
                        : $"{a.Patient.FullName} with {a.Doctor.FullName}";
                var details = $"{who} \u00b7 {UiHelper.Date(a.AppointmentDate)}, {UiHelper.Time(a.AppointmentTime)}";
                return new NotificationUpdate(l.Action, details, a.Id, l.ActionTime, l.ActionTime > lastSeen);
            }).ToList();
        }
    }
}
