using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using Nodaly_Clinic_Appointment_System.Data;
using Nodaly_Clinic_Appointment_System.Helpers;
using Nodaly_Clinic_Appointment_System.Models.Nodaly;

namespace Nodaly_Clinic_Appointment_System.Controllers
{
    // Doctor: own schedule and appointments, consultation records for own patients only (BR-5)
    [Authorize(Roles = "Doctor")]
    public class DoctorController : AppController
    {
        private Doctor _doctor = null!;

        public DoctorController(ApplicationDBContext db) : base(db) { }

        public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            int.TryParse(context.HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid);
            var doctor = await _db.Doctors.Include(d => d.Clinic).Include(d => d.User).FirstOrDefaultAsync(d => d.UserId == uid);
            if (doctor == null || doctor.ApprovalStatus != DoctorApprovalStatus.Approved)
            {
                // This runs before SessionGuard, so end the session here
                await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                TempData["Error"] = AuthHelper.AffiliationDenied;
                context.Result = new RedirectToActionResult("SignInView", "Nodaly", null);
                return;
            }
            _doctor = doctor;
            await next();
        }

        private IQueryable<Appointment> MyAppointments() => _db.Appointments.Where(a => a.DoctorId == _doctor.Id);

        public async Task<IActionResult> Dashboard()
        {
            var today = DateOnly.FromDateTime(DateTime.Now);
            var mine = MyAppointments();

            ViewBag.Doctor = _doctor;
            ViewBag.StatusCounts = await mine.GroupBy(a => a.Status)
                .Select(g => new { g.Key, N = g.Count() })
                .ToDictionaryAsync(x => x.Key, x => x.N);
            ViewBag.TodayCount = await mine.CountAsync(a => a.AppointmentDate == today && a.Status == AppointmentStatus.Approved);
            ViewBag.NeedsRecord = await mine.CountAsync(a => a.Status == AppointmentStatus.Approved
                                                              && a.AppointmentDate <= today && a.Consultation == null);
            ViewBag.PatientsSeen = await mine.Where(a => a.Status == AppointmentStatus.Completed)
                .Select(a => a.PatientId).Distinct().CountAsync();

            ViewBag.TodayList = await mine.Include(a => a.Patient)
                .Where(a => a.AppointmentDate == today && a.Status == AppointmentStatus.Approved)
                .OrderBy(a => a.AppointmentTime).ToListAsync();
            ViewBag.Upcoming = await mine.Include(a => a.Patient)
                .Where(a => a.AppointmentDate > today && a.Status == AppointmentStatus.Approved)
                .OrderBy(a => a.AppointmentDate).ThenBy(a => a.AppointmentTime).Take(6).ToListAsync();
            return View();
        }

        // ---------------- Notifications ----------------

        public async Task<IActionResult> Notifications()
        {
            var model = await NotificationHelper.BuildAsync(_db, "Doctor", UserId,
                NotificationHelper.LastSeen(Request, UserId));
            NotificationHelper.MarkSeen(Response, UserId);
            return View(model);
        }

        public async Task<IActionResult> Appointments(string? status)
        {
            var q = MyAppointments().Include(a => a.Patient).Include(a => a.Consultation).AsQueryable();
            if (Enum.TryParse<AppointmentStatus>(status, out var s)) q = q.Where(a => a.Status == s);

            ViewBag.Rows = await q.OrderByDescending(a => a.AppointmentDate).ThenByDescending(a => a.AppointmentTime)
                .Take(200).ToListAsync();
            ViewBag.Status = status;
            return View();
        }

        public async Task<IActionResult> Schedule()
        {
            var today = DateOnly.FromDateTime(DateTime.Now);
            ViewBag.Doctor = _doctor;
            ViewBag.Schedules = (await _db.DoctorSchedules.Where(s => s.DoctorId == _doctor.Id).ToListAsync())
                .OrderBy(s => UiHelper.DayOrder(s.DayOfWeek)).ThenBy(s => s.SpecificDate).ThenBy(s => s.StartTime)
                .ToList();
            ViewBag.Blocks = await _db.DoctorScheduleBlocks.Where(b => b.DoctorId == _doctor.Id && b.BlockDate >= today)
                .OrderBy(b => b.BlockDate).ThenBy(b => b.StartTime).ToListAsync();
            ViewBag.Affected = await ScheduleHelper.GetAffectedAppointmentsAsync(_db, _doctor.Id);
            ViewBag.Booked = await MyAppointments().Include(a => a.Patient)
                .Where(a => a.AppointmentDate >= today &&
                            (a.Status == AppointmentStatus.Approved || a.Status == AppointmentStatus.Pending))
                .OrderBy(a => a.AppointmentDate).ThenBy(a => a.AppointmentTime).Take(50).ToListAsync();
            return View();
        }

        // ---------------- Consultation record (CON-1..CON-3, BR-8) ----------------

        [HttpGet]
        public async Task<IActionResult> Consultation(int id)
        {
            var a = await MyAppointments().Include(x => x.Patient).Include(x => x.Consultation)
                .FirstOrDefaultAsync(x => x.Id == id);
            if (a == null) return NotFound();
            if (a.Status != AppointmentStatus.Approved && a.Status != AppointmentStatus.Completed)
                return Fail("Consultation records can only be written for approved appointments.", nameof(Appointments));

            ViewBag.Appt = a;
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Consultation(int id, DateOnly consultationDate, string? diagnosis, string? treatmentNotes)
        {
            var a = await MyAppointments().Include(x => x.Patient).Include(x => x.Consultation)
                .FirstOrDefaultAsync(x => x.Id == id);
            if (a == null) return NotFound();
            if (a.Status != AppointmentStatus.Approved && a.Status != AppointmentStatus.Completed)
                return Fail("Consultation records can only be written for approved appointments.", nameof(Appointments));

            diagnosis = (diagnosis ?? "").Trim();
            treatmentNotes = (treatmentNotes ?? "").Trim();

            string? error = null;
            if (consultationDate == default) error = "Please enter the consultation date.";
            else if (diagnosis.Length == 0) error = "Please enter the diagnosis.";
            else if (treatmentNotes.Length == 0) error = "Please enter the treatment notes.";
            else if (consultationDate > DateOnly.FromDateTime(DateTime.Now)) error = "The consultation date cannot be in the future.";

            if (error != null)
            {
                ViewBag.Appt = a;
                ViewBag.Error = error;
                ViewBag.Date = consultationDate;
                ViewBag.Diagnosis = diagnosis;
                ViewBag.Notes = treatmentNotes;
                return View();
            }

            var isNew = a.Consultation == null;
            if (isNew)
            {
                a.Consultation = new ConsultationRecord { AppointmentId = a.Id };
            }
            a.Consultation!.ConsultationDate = consultationDate;
            a.Consultation.Diagnosis = diagnosis;
            a.Consultation.TreatmentNotes = treatmentNotes;
            await _db.SaveChangesAsync();

            // The log records that a record was saved, never its content
            await LogAsync($"{(isNew ? "Created" : "Updated")} consultation record for appointment #{a.Id}",
                "ConsultationRecords", a.Consultation.Id);
            return Done("Consultation record saved.", nameof(Consultation), new { id });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Complete(int id)
        {
            var a = await MyAppointments().Include(x => x.Consultation).FirstOrDefaultAsync(x => x.Id == id);
            if (a == null) return NotFound();
            if (a.Status != AppointmentStatus.Approved)
                return Fail("Only approved appointments can be marked as completed.", nameof(Appointments));
            if (a.Consultation == null)    // BR-8
                return Fail("Save the consultation record first.", nameof(Consultation), new { id });

            if (a.AppointmentDate > DateOnly.FromDateTime(DateTime.Now))
                return Fail("A future appointment cannot be marked as completed.", nameof(Appointments));

            a.Status = AppointmentStatus.Completed;
            var closed = await ChangeRequestHelper.CloseOpenAsync(_db, a, UserId, "The appointment was completed.");
            await _db.SaveChangesAsync();
            foreach (var r in closed)
                await LogAsync($"Closed appointment change request #{r.Id}", "AppointmentRequests", r.Id);
            await LogAsync($"Marked appointment #{a.Id} as completed", "Appointments", a.Id);
            return Done("Appointment marked as completed.", nameof(Appointments));
        }

        // ---------------- Profile ----------------
        // Email, PRC number and clinic are read-only: the clinic approved the doctor under them.

        [HttpGet]
        public IActionResult Profile()
        {
            ViewBag.D = _doctor;
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(string fullName, string contactNumber, string specialization)
        {
            _doctor.FullName = (fullName ?? "").Trim();
            _doctor.ContactNumber = (contactNumber ?? "").Trim();
            _doctor.Specialization = (specialization ?? "").Trim();

            var error = Nodaly_Clinic_Appointment_System.Helpers.AuthHelper.ValidateModel(_doctor);
            if (error != null)
            {
                ViewBag.Error = error;
                ViewBag.D = _doctor;
                return View();
            }

            await _db.SaveChangesAsync();
            await LogAsync("Updated own profile", "Doctors", _doctor.Id);
            return Done("Profile updated.", nameof(Profile));
        }

        // ---------------- Appointment details popup ----------------

        [HttpGet]
        public async Task<IActionResult> AppointmentDetails(int id)
        {
            var a = await MyAppointments()
                .Include(x => x.Patient)
                .Include(x => x.Doctor).ThenInclude(d => d.Clinic)
                .Include(x => x.ApprovedByClinic)
                .Include(x => x.Consultation)
                .FirstOrDefaultAsync(x => x.Id == id);
            if (a == null) return NotFound();
            return Json(AppointmentDetailsHelper.Build(a, "Doctor"));
        }
    }
}
