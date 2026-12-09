using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nodaly_Clinic_Appointment_System.Data;
using Nodaly_Clinic_Appointment_System.Models.Nodaly;

namespace Nodaly_Clinic_Appointment_System.Controllers
{
    // Admin: approves clinics, manages accounts, read-only view of records, activity log.
    // Never reads or selects Diagnosis / TreatmentNotes (SRS CON-5, BR-6).
    [Authorize(Roles = "Admin")]
    public class AdminController : AppController
    {
        public AdminController(ApplicationDBContext db) : base(db) { }

        public async Task<IActionResult> Dashboard()
        {
            ViewBag.Patients = await _db.Patients.CountAsync();
            ViewBag.Doctors = await _db.Doctors.CountAsync();
            ViewBag.Clinics = await _db.Clinics.CountAsync(c => c.ApplicationStatus == ClinicApplicationStatus.Approved);
            ViewBag.Admins = await _db.Admins.CountAsync();
            ViewBag.PendingClinics = await _db.Clinics.CountAsync(c => c.ApplicationStatus == ClinicApplicationStatus.Pending);
            ViewBag.StatusCounts = await _db.Appointments
                .GroupBy(a => a.Status)
                .Select(g => new { g.Key, N = g.Count() })
                .ToDictionaryAsync(x => x.Key, x => x.N);
            ViewBag.PendingList = await _db.Clinics
                .Where(c => c.ApplicationStatus == ClinicApplicationStatus.Pending)
                .OrderBy(c => c.DateApplied).Take(5).ToListAsync();
            ViewBag.Recent = await _db.ActivityLogs.Include(l => l.User)
                .OrderByDescending(l => l.ActionTime).Take(8).ToListAsync();
            return View();
        }

        // ---------------- Clinic applications ----------------

        public async Task<IActionResult> Clinics(string? status)
        {
            var q = _db.Clinics.Include(c => c.User).Include(c => c.Doctors).AsQueryable();
            if (Enum.TryParse<ClinicApplicationStatus>(status, out var s))
                q = q.Where(c => c.ApplicationStatus == s);

            ViewBag.Rows = await q.OrderByDescending(c => c.DateApplied).ToListAsync();
            ViewBag.Status = status;
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ReviewClinic(int id, string decision)
        {
            var clinic = await _db.Clinics.FindAsync(id);
            if (clinic == null) return NotFound();

            ClinicApplicationStatus? target = decision switch
            {
                "Approve" => ClinicApplicationStatus.Approved,
                "Reject" => ClinicApplicationStatus.Rejected,
                _ => null
            };
            if (target == null || clinic.ApplicationStatus == target)
                return Fail("Nothing to change for that clinic.", nameof(Clinics));

            clinic.ApplicationStatus = target.Value;
            clinic.DateReviewed = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            await LogAsync($"{target} clinic application: {clinic.ClinicName}", "Clinics", clinic.Id);

            return Done($"{clinic.ClinicName} was {target.ToString()!.ToLower()}.", nameof(Clinics));
        }

        // ---------------- User accounts ----------------

        public async Task<IActionResult> Users(string? role, string? q)
        {
            var query = _db.Users
                .Include(u => u.Admin).Include(u => u.Clinic)
                .Include(u => u.Doctor).Include(u => u.Patient)
                .AsQueryable();

            if (Enum.TryParse<UserRole>(role, out var r)) query = query.Where(u => u.Role == r);
            if (!string.IsNullOrWhiteSpace(q)) query = query.Where(u => u.Email.Contains(q));

            ViewBag.Rows = await query.OrderByDescending(u => u.CreatedAt).Take(300).ToListAsync();
            ViewBag.Role = role;
            ViewBag.Q = q;
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleActive(int id, string? returnTo)
        {
            var target = returnTo == nameof(Doctors) ? nameof(Doctors) : nameof(Users);

            var user = await _db.Users.FindAsync(id);
            if (user == null) return NotFound();

            if (user.IsActive)
            {
                if (user.Id == UserId)
                    return Fail("You cannot deactivate your own account.", target);

                // SRS ADM-8 / BR-11: always keep at least one active admin
                if (user.Role == UserRole.Admin &&
                    await _db.Users.CountAsync(u => u.Role == UserRole.Admin && u.IsActive) <= 1)
                    return Fail("At least one active admin account must remain.", target);
            }

            user.IsActive = !user.IsActive;
            await _db.SaveChangesAsync();
            await LogAsync($"{(user.IsActive ? "Activated" : "Deactivated")} {user.Role} account", "Users", user.Id);

            return Done($"Account {(user.IsActive ? "activated" : "deactivated")}.", target);
        }

        // ---------------- Read-only lists ----------------

        public async Task<IActionResult> Doctors()
        {
            ViewBag.Rows = await _db.Doctors
                .Include(d => d.Clinic).Include(d => d.User)
                .OrderBy(d => d.FullName).ToListAsync();
            return View();
        }

        public async Task<IActionResult> Patients(string? q)
        {
            var query = _db.Patients.Include(p => p.User).AsQueryable();
            if (!string.IsNullOrWhiteSpace(q))
                query = query.Where(p => p.FullName.Contains(q) || p.Id.ToString() == q);

            ViewBag.Rows = await query.OrderBy(p => p.FullName).Take(300).ToListAsync();
            ViewBag.Q = q;
            return View();
        }

        public async Task<IActionResult> Appointments(string? status)
        {
            var query = _db.Appointments
                .Include(a => a.Patient)
                .Include(a => a.Doctor).ThenInclude(d => d.Clinic)
                .AsQueryable();
            if (Enum.TryParse<AppointmentStatus>(status, out var s)) query = query.Where(a => a.Status == s);

            ViewBag.Rows = await query
                .OrderByDescending(a => a.AppointmentDate).ThenByDescending(a => a.AppointmentTime)
                .Take(300).ToListAsync();
            ViewBag.Status = status;
            return View();
        }

        // ---------------- Activity log ----------------

        public async Task<IActionResult> ActivityLog(string? q, int page = 1)
        {
            const int size = 50;
            page = Math.Max(1, page);

            var query = _db.ActivityLogs.Include(l => l.User).AsQueryable();
            if (!string.IsNullOrWhiteSpace(q))
                query = query.Where(l => l.Action.Contains(q) || (l.User != null && l.User.Email.Contains(q)));

            var total = await query.CountAsync();
            ViewBag.Rows = await query.OrderByDescending(l => l.ActionTime)
                .Skip((page - 1) * size).Take(size).ToListAsync();
            ViewBag.Q = q;
            ViewBag.Page = page;
            ViewBag.Pages = Math.Max(1, (int)Math.Ceiling(total / (double)size));
            ViewBag.Total = total;
            return View();
        }
    }
}
