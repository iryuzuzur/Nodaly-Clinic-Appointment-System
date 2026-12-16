using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nodaly_Clinic_Appointment_System.Data;
using Nodaly_Clinic_Appointment_System.Helpers;
using Nodaly_Clinic_Appointment_System.Models.Nodaly;
using AppUser = Nodaly_Clinic_Appointment_System.Models.Nodaly.User;

namespace Nodaly_Clinic_Appointment_System.Controllers
{
    // Admin: approves clinics, manages accounts (from each role's own panel), read-only view of records, activity log.
    // Never reads or selects Diagnosis / TreatmentNotes (SRS CON-5, BR-6).
    [Authorize(Roles = "Admin")]
    public class AdminController : AppController
    {
        private readonly IConfiguration _config;

        public AdminController(ApplicationDBContext db, IConfiguration config) : base(db)
        {
            _config = config;
        }

        private int SlotMinutes => _config.GetValue("Scheduling:SlotMinutes", ScheduleHelper.DefaultSlotMinutes);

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
            ViewBag.PendingEmails = await _db.EmailChangeRequests.CountAsync(r => r.Status == RequestStatus.Pending
                && (r.ClinicStatus == null || r.ClinicStatus == RequestStatus.Approved));
            ViewBag.Recent = await _db.ActivityLogs.Include(l => l.User)
                .OrderByDescending(l => l.ActionTime).Take(8).ToListAsync();
            return View();
        }

        // ---------------- Notifications ----------------

        public async Task<IActionResult> Notifications()
        {
            var model = await NotificationHelper.BuildAsync(_db, "Admin", UserId,
                NotificationHelper.LastSeen(Request, UserId));
            NotificationHelper.MarkSeen(Response, UserId);
            return View(model);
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
                return Fail("Nothing to change for that clinic.", BackTo(nameof(Clinics)));

            clinic.ApplicationStatus = target.Value;
            clinic.DateReviewed = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            await LogAsync($"{target} clinic application: {clinic.ClinicName}", "Clinics", clinic.Id);

            return Done($"{clinic.ClinicName} was {target.ToString()!.ToLower()}.", BackTo(nameof(Clinics)));
        }

        // ---------------- Account operations ----------------
        // There is no separate "Users" page. Each role's panel (Admins, Clinics, Doctors, Patients)
        // carries its own account buttons: activate / deactivate.
        // After an operation the admin lands back on the panel (and filter) they came from.

        private static string PanelFor(UserRole role) => role switch
        {
            UserRole.Doctor => nameof(Doctors),
            UserRole.Patient => nameof(Patients),
            UserRole.Clinic => nameof(Clinics),
            _ => nameof(Admins)
        };

        public async Task<IActionResult> Admins(string? q)
        {
            var query = _db.Admins.Include(a => a.User).AsQueryable();
            if (!string.IsNullOrWhiteSpace(q))
                query = query.Where(a => a.FullName.Contains(q) || a.User.Email.Contains(q));

            ViewBag.Rows = await query.OrderBy(a => a.FullName).ToListAsync();
            ViewBag.Q = q;
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleActive(int id)
        {
            var user = await _db.Users.FindAsync(id);
            if (user == null) return NotFound();
            var target = PanelFor(user.Role);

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

        // SRS ADM-2: update a user account (the sign-in email)
        [HttpGet]
        public async Task<IActionResult> UserEdit(int id)
        {
            var u = await _db.Users
                .Include(x => x.Admin).Include(x => x.Clinic)
                .Include(x => x.Doctor).Include(x => x.Patient)
                .FirstOrDefaultAsync(x => x.Id == id);
            if (u == null) return NotFound();

            ViewBag.U = u;
            ViewBag.Back = PanelFor(u.Role);
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> UserEdit(int id, string email)
        {
            var u = await _db.Users
                .Include(x => x.Admin).Include(x => x.Clinic)
                .Include(x => x.Doctor).Include(x => x.Patient)
                .FirstOrDefaultAsync(x => x.Id == id);
            if (u == null) return NotFound();

            email = AuthHelper.NormalizeEmail(email);
            u.Email = email;

            var error = AuthHelper.ValidateModel(u);
            if (error == null && await _db.Users.AnyAsync(x => x.Email == email && x.Id != id))
                error = "That email is already registered.";
            if (error == null)
            {
                try
                {
                    await _db.SaveChangesAsync();
                }
                catch (DbUpdateException)
                {
                    error = "Could not save the account. That email may already be registered.";
                }
            }

            if (error != null)
            {
                ViewBag.Error = error;
                ViewBag.U = u;
                ViewBag.Back = PanelFor(u.Role);
                return View();
            }

            await LogAsync($"Updated {u.Role} account", "Users", u.Id);
            return Done("Account updated.", PanelFor(u.Role));
        }

        // ---------------- Doctors: view, add, update ----------------

        public async Task<IActionResult> Doctors()
        {
            ViewBag.Rows = await _db.Doctors
                .Include(d => d.Clinic).Include(d => d.User).Include(d => d.Schedules)
                .OrderBy(d => d.FullName).ToListAsync();
            return View();
        }

        private async Task LoadApprovedClinicsAsync()
        {
            ViewBag.Clinics = await _db.Clinics
                .Where(c => c.ApplicationStatus == ClinicApplicationStatus.Approved)
                .OrderBy(c => c.ClinicName).ToListAsync();
        }

        [HttpGet]
        public async Task<IActionResult> DoctorCreate()
        {
            ViewBag.Mode = "Create";
            await LoadApprovedClinicsAsync();
            return View("DoctorForm");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> DoctorCreate(string fullName, string email, string contactNumber,
            string password, string specialization, string licenseNumber, int clinicId)
        {
            email = AuthHelper.NormalizeEmail(email);
            licenseNumber = (licenseNumber ?? "").Trim();

            var error = AuthHelper.ValidatePassword(password, password);
            if (error == null && await _db.Users.AnyAsync(u => u.Email == email))
                error = "That email is already registered.";
            if (error == null && !await _db.Clinics.AnyAsync(c =>
                    c.Id == clinicId && c.ApplicationStatus == ClinicApplicationStatus.Approved))
                error = "Please select an approved clinic.";
            if (error == null && await _db.Doctors.AnyAsync(d => d.LicenseNumber == licenseNumber))
                error = "That license number is already registered.";

            var user = new AppUser { Email = email, Role = UserRole.Doctor, RecoveryCode = AuthHelper.NewRecoveryCode() };
            user.PasswordHash = AuthHelper.HashPassword(user, password ?? "");
            var doctor = new Doctor
            {
                FullName = (fullName ?? "").Trim(),
                Specialization = (specialization ?? "").Trim(),
                LicenseNumber = licenseNumber,
                ContactNumber = (contactNumber ?? "").Trim(),
                ClinicId = clinicId,
                ApprovalStatus = DoctorApprovalStatus.Approved
            };
            user.Doctor = doctor;

            error ??= AuthHelper.ValidateModel(user) ?? AuthHelper.ValidateModel(doctor);
            if (error == null)
            {
                try
                {
                    _db.Users.Add(user);
                    await _db.SaveChangesAsync();
                }
                catch (DbUpdateException)
                {
                    error = "Could not save the doctor. Some details may already be registered.";
                }
            }

            if (error != null)
            {
                ViewBag.Mode = "Create";
                ViewBag.Error = error;
                ViewBag.D = doctor;
                ViewBag.Email = email;
                await LoadApprovedClinicsAsync();
                return View("DoctorForm");
            }

            await LogAsync($"Added doctor profile: {doctor.FullName}", "Doctors", doctor.Id);
            return Done("Doctor added. Share the temporary password with the doctor so they can sign in.", nameof(Doctors));
        }

        [HttpGet]
        public async Task<IActionResult> DoctorEdit(int id)
        {
            var d = await _db.Doctors.Include(x => x.User).Include(x => x.Clinic)
                .FirstOrDefaultAsync(x => x.Id == id);
            if (d == null) return NotFound();

            ViewBag.Mode = "Edit";
            ViewBag.D = d;
            ViewBag.Email = d.User.Email;
            return View("DoctorForm");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> DoctorEdit(int id, string fullName, string contactNumber,
            string specialization, string licenseNumber)
        {
            var d = await _db.Doctors.Include(x => x.User).Include(x => x.Clinic)
                .FirstOrDefaultAsync(x => x.Id == id);
            if (d == null) return NotFound();

            d.FullName = (fullName ?? "").Trim();
            d.Specialization = (specialization ?? "").Trim();
            d.LicenseNumber = (licenseNumber ?? "").Trim();
            d.ContactNumber = (contactNumber ?? "").Trim();

            var error = AuthHelper.ValidateModel(d);
            if (error == null && await _db.Doctors.AnyAsync(x => x.LicenseNumber == d.LicenseNumber && x.Id != id))
                error = "That license number is already registered.";
            if (error == null)
            {
                try
                {
                    await _db.SaveChangesAsync();
                }
                catch (DbUpdateException)
                {
                    error = "Could not save the doctor. The license number may already be registered.";
                }
            }

            if (error != null)
            {
                ViewBag.Mode = "Edit";
                ViewBag.Error = error;
                ViewBag.D = d;
                ViewBag.Email = d.User.Email;
                return View("DoctorForm");
            }

            await LogAsync($"Updated doctor profile: {d.FullName}", "Doctors", d.Id);
            return Done("Doctor profile updated.", nameof(Doctors));
        }

        // ---------------- Doctor availability schedules (SRS DOC-3) ----------------

        public async Task<IActionResult> Schedule(int id)
        {
            var d = await _db.Doctors.Include(x => x.Schedules).Include(x => x.ScheduleBlocks)
                .FirstOrDefaultAsync(x => x.Id == id);
            if (d == null) return NotFound();
            ViewBag.Doctor = d;
            ViewBag.SlotMinutes = SlotMinutes;   // default length offered in the form
            ViewBag.Affected = await ScheduleHelper.GetAffectedAppointmentsAsync(_db, d.Id);
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> AddSchedule(int doctorId, string? type, string? day, DateOnly? specificDate,
            TimeOnly startTime, TimeOnly endTime, int slotMinutes, DateOnly? effectiveFrom, DateOnly? effectiveUntil)
        {
            var d = await _db.Doctors.FirstOrDefaultAsync(x => x.Id == doctorId);
            if (d == null) return NotFound();

            var (s, error) = await ScheduleHelper.AddScheduleAsync(_db, d.Id,
                new ScheduleInput(type, day, specificDate, startTime, endTime, slotMinutes, effectiveFrom, effectiveUntil));
            if (error != null) return Fail(error, nameof(Schedule), new { id = doctorId });

            var what = s!.SpecificDate != null ? $"{s.SpecificDate:yyyy-MM-dd}" : s.DayOfWeek.ToString();
            await LogAsync($"Added schedule for {d.FullName}: {what} {startTime:HH:mm}-{endTime:HH:mm}", "DoctorSchedules", s.Id);
            return Done("Availability added.", nameof(Schedule), new { id = doctorId });
        }

        // Turns a schedule off or on without deleting it
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleSchedule(int id)
        {
            var s = await _db.DoctorSchedules.Include(x => x.Doctor)
                .FirstOrDefaultAsync(x => x.Id == id);
            if (s == null) return NotFound();

            var turnOn = !s.IsActive;
            var error = await ScheduleHelper.SetActiveAsync(_db, s, turnOn);
            if (error != null) return Fail(error, nameof(Schedule), new { id = s.DoctorId });

            await LogAsync($"{(turnOn ? "Turned on" : "Turned off")} a schedule of {s.Doctor.FullName}", "DoctorSchedules", s.Id);
            var note = turnOn ? "" : await ScheduleHelper.AffectedNoteAsync(_db, s.DoctorId);
            return Done((turnOn ? "Schedule turned on." : "Schedule turned off.") + note, nameof(Schedule), new { id = s.DoctorId });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteSchedule(int id)
        {
            var s = await _db.DoctorSchedules.Include(x => x.Doctor)
                .FirstOrDefaultAsync(x => x.Id == id);
            if (s == null) return NotFound();

            var doctorId = s.DoctorId;
            _db.DoctorSchedules.Remove(s);
            await _db.SaveChangesAsync();
            await LogAsync($"Removed a schedule of {s.Doctor.FullName}", "DoctorSchedules", id);
            return Done("Schedule removed." + await ScheduleHelper.AffectedNoteAsync(_db, doctorId),
                nameof(Schedule), new { id = doctorId });
        }

        // Blocked period: hospital duty, meeting, leave... removed from the bookable slots
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> AddBlock(int doctorId, DateOnly blockDate, TimeOnly startTime, TimeOnly endTime,
            string? reason, bool allDay)
        {
            var d = await _db.Doctors.FirstOrDefaultAsync(x => x.Id == doctorId);
            if (d == null) return NotFound();

            var (b, error) = await ScheduleHelper.AddBlockAsync(_db, d.Id, blockDate, startTime, endTime, reason, allDay);
            if (error != null) return Fail(error, nameof(Schedule), new { id = doctorId });

            await LogAsync($"Blocked time for {d.FullName}: {blockDate:yyyy-MM-dd} {b!.StartTime:HH:mm}-{b.EndTime:HH:mm}", "DoctorScheduleBlocks", b.Id);
            return Done("Blocked period added." + await ScheduleHelper.AffectedNoteAsync(_db, d.Id),
                nameof(Schedule), new { id = doctorId });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteBlock(int id)
        {
            var b = await _db.DoctorScheduleBlocks.Include(x => x.Doctor)
                .FirstOrDefaultAsync(x => x.Id == id);
            if (b == null) return NotFound();

            var doctorId = b.DoctorId;
            _db.DoctorScheduleBlocks.Remove(b);
            await _db.SaveChangesAsync();
            await LogAsync($"Removed a blocked period of {b.Doctor.FullName}", "DoctorScheduleBlocks", id);
            return Done("Blocked period removed.", nameof(Schedule), new { id = doctorId });
        }

        // ---------------- Read-only lists ----------------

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

        // ---------------- Email change requests (final approval) ----------------

        public async Task<IActionResult> EmailRequests()
        {
            ViewBag.Rows = await _db.EmailChangeRequests
                .Include(r => r.User).ThenInclude(u => u.Patient)
                .Include(r => r.User).ThenInclude(u => u.Doctor)
                .Include(r => r.User).ThenInclude(u => u.Clinic)
                .OrderByDescending(r => r.Status == RequestStatus.Pending).ThenByDescending(r => r.CreatedAt).Take(200).ToListAsync();
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ReviewEmail(int id, string decision)
        {
            if (decision != "Approve" && decision != "Reject") return BadRequest();
            var approve = decision == "Approve";

            var (r, error) = await EmailChangeHelper.AdminReviewAsync(_db, id, UserId, approve);
            if (error != null) return Fail(error, BackTo(nameof(EmailRequests)));

            await LogAsync($"Admin {(approve ? "approved" : "rejected")} email change request #{r!.Id}", "EmailChangeRequests", r.Id);
            if (approve)
                await LogAsync($"Changed sign-in email of {r.User.Role} account", "Users", r.UserId);
            return Done(approve ? "Email address changed." : "Request rejected.", BackTo(nameof(EmailRequests)));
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
            ViewBag.Rows = await query.OrderByDescending(l => l.ActionTime).ThenByDescending(l => l.Id)
                .Skip((page - 1) * size).Take(size).ToListAsync();
            ViewBag.Q = q;
            ViewBag.Page = page;
            ViewBag.Pages = Math.Max(1, (int)Math.Ceiling(total / (double)size));
            ViewBag.Total = total;
            return View();
        }

        // ---------------- Profile ----------------
        // Email is the login and stays read-only.

        private Task<Admin?> MyAdminAsync() =>
            _db.Admins.Include(a => a.User).FirstOrDefaultAsync(a => a.UserId == UserId);

        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var admin = await MyAdminAsync();
            if (admin == null) return Forbid();
            ViewBag.A = admin;
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(string fullName)
        {
            var admin = await MyAdminAsync();
            if (admin == null) return Forbid();

            admin.FullName = (fullName ?? "").Trim();
            var error = AuthHelper.ValidateModel(admin);
            if (error != null)
            {
                ViewBag.Error = error;
                ViewBag.A = admin;
                return View();
            }

            await _db.SaveChangesAsync();
            await LogAsync("Updated own profile", "Admins", admin.Id);
            return Done("Profile updated.", nameof(Profile));
        }

        // ---------------- Appointment details popup ----------------

        [HttpGet]
        public async Task<IActionResult> AppointmentDetails(int id)
        {
            var a = await _db.Appointments
                .Include(x => x.Patient)
                .Include(x => x.Doctor).ThenInclude(d => d.Clinic)
                .Include(x => x.ApprovedByClinic)
                .Include(x => x.Consultation)
                .FirstOrDefaultAsync(x => x.Id == id);
            if (a == null) return NotFound();
            return Json(AppointmentDetailsHelper.Build(a, "Admin"));
        }

        // ---------------- Profile popup + recovery code ----------------

        // Details of any account, opened from the Admins / Patients / Doctors / Clinics lists. No recovery code in here.
        [HttpGet]
        public async Task<IActionResult> UserProfile(int id)
        {
            var u = await _db.Users
                .Include(x => x.Admin).Include(x => x.Clinic).Include(x => x.Patient)
                .Include(x => x.Doctor).ThenInclude(d => d.Clinic)
                .FirstOrDefaultAsync(x => x.Id == id);
            if (u == null) return NotFound();

            Response.Headers.CacheControl = "no-store";
            return Json(UserProfileHelper.Build(u));
        }

        // Every press of "Show code" lands here. The view is written to the Activity Log first
        // (the code itself is never logged), and only then is the code returned.
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> RevealRecoveryCode(int id)
        {
            var u = await _db.Users.FirstOrDefaultAsync(x => x.Id == id);
            if (u == null) return NotFound();

            await LogAsync($"Viewed the recovery code of {u.Role} account {u.Email}", "Users", u.Id);

            Response.Headers.CacheControl = "no-store";
            return Json(new { code = u.RecoveryCode });
        }
    }
}
