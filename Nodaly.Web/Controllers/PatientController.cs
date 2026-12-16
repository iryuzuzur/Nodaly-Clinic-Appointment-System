using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using Nodaly_Clinic_Appointment_System.Data;
using Nodaly_Clinic_Appointment_System.Helpers;
using Nodaly_Clinic_Appointment_System.Models.Nodaly;

namespace Nodaly_Clinic_Appointment_System.Controllers
{
    // Patient: requests appointments and changes to them, reads own consultation records, edits own profile
    [Authorize(Roles = "Patient")]
    public class PatientController : AppController
    {
        private readonly IConfiguration _config;
        private Patient _patient = null!;

        public PatientController(ApplicationDBContext db, IConfiguration config) : base(db)
        {
            _config = config;
        }

        private int SlotMinutes => _config.GetValue("Scheduling:SlotMinutes", ScheduleHelper.DefaultSlotMinutes);

        public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            int.TryParse(context.HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid);
            var patient = await _db.Patients.Include(p => p.User).FirstOrDefaultAsync(p => p.UserId == uid);
            if (patient == null)
            {
                context.Result = new ForbidResult();
                return;
            }
            _patient = patient;
            await next();
        }

        private IQueryable<Appointment> MyAppointments() => _db.Appointments.Where(a => a.PatientId == _patient.Id);

        public async Task<IActionResult> Dashboard()
        {
            var today = DateOnly.FromDateTime(DateTime.Now);
            ViewBag.Patient = _patient;
            ViewBag.StatusCounts = await MyAppointments().GroupBy(a => a.Status)
                .Select(g => new { g.Key, N = g.Count() })
                .ToDictionaryAsync(x => x.Key, x => x.N);
            ViewBag.RecordCount = await _db.ConsultationRecords.CountAsync(c => c.Appointment.PatientId == _patient.Id);
            ViewBag.Upcoming = await MyAppointments().Include(a => a.Doctor).ThenInclude(d => d.Clinic)
                .Where(a => a.AppointmentDate >= today &&
                            (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved))
                .OrderBy(a => a.AppointmentDate).ThenBy(a => a.AppointmentTime).Take(5).ToListAsync();
            return View();
        }

        // ---------------- Notifications ----------------

        public async Task<IActionResult> Notifications()
        {
            var model = await NotificationHelper.BuildAsync(_db, "Patient", UserId,
                NotificationHelper.LastSeen(Request, UserId));
            NotificationHelper.MarkSeen(Response, UserId);
            return View(model);
        }

        // ---------------- Request appointment (APT-1, APT-2, DOC-4) ----------------
        // (named RequestAppointment because 'Request' would hide ControllerBase.Request)

        [HttpGet]
        public async Task<IActionResult> RequestAppointment(int? doctorId, DateOnly? date)
        {
            ViewBag.Doctors = await _db.Doctors.Include(d => d.Clinic)
                .Where(d => d.ApprovalStatus == DoctorApprovalStatus.Approved && d.User.IsActive
                            && d.Clinic.ApplicationStatus == ClinicApplicationStatus.Approved)
                .OrderBy(d => d.FullName).ToListAsync();
            ViewBag.DoctorId = doctorId;
            ViewBag.Date = date;
            ViewBag.Slots = null;
            if (doctorId.HasValue)
            {
                var view = await ScheduleHelper.GetPublicViewAsync(_db, doctorId.Value);
                ViewBag.Schedules = view.Schedules;
                ViewBag.Blocks = view.Blocks;
                if (date.HasValue)
                    ViewBag.Slots = await ScheduleHelper.GetOpenSlotsAsync(_db, doctorId.Value, date.Value);
            }
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> RequestAppointment(int doctorId, DateOnly date, TimeOnly time, string? reason)
        {
            var (appt, error) = await ScheduleHelper.BookAsync(_db, _patient.Id, doctorId, date, time, reason);
            if (error != null)
                return Fail(error, nameof(RequestAppointment), new { doctorId, date = date.ToString("yyyy-MM-dd") });

            await LogAsync($"Requested appointment #{appt!.Id}", "Appointments", appt.Id);
            return Done("Request sent. It stays Pending until the clinic approves it.", nameof(Appointments));
        }

        // ---------------- My appointments (TRK-3, APT-6) ----------------

        public async Task<IActionResult> Appointments(string? status)
        {
            var q = MyAppointments().Include(a => a.Doctor).ThenInclude(d => d.Clinic).AsQueryable();
            if (Enum.TryParse<AppointmentStatus>(status, out var s)) q = q.Where(a => a.Status == s);

            ViewBag.Rows = await q.OrderByDescending(a => a.AppointmentDate).ThenByDescending(a => a.AppointmentTime)
                .Take(200).ToListAsync();
            ViewBag.Status = status;
            ViewBag.Requests = await _db.AppointmentRequests.Where(r => r.Appointment.PatientId == _patient.Id)
                .OrderByDescending(r => r.CreatedAt).Take(100).ToListAsync();
            return View();
        }

        // ---------------- Reschedule / cancellation requests (the clinic decides) ----------------

        private Task<Appointment?> MyAppointmentAsync(int id) =>
            MyAppointments().Include(a => a.Doctor).ThenInclude(d => d.Clinic)
                .FirstOrDefaultAsync(a => a.Id == id);

        [HttpGet]
        public async Task<IActionResult> ChangeRequest(int id, AppointmentRequestType type, DateOnly? date)
        {
            var a = await MyAppointmentAsync(id);
            if (a == null) return NotFound();
            if (!ChangeRequestHelper.IsOpen(a))
                return Fail("Requests are only allowed for pending or approved appointments.", nameof(Appointments));

            ViewBag.Appt = a;
            ViewBag.Type = type;
            ViewBag.Date = date;
            ViewBag.Slots = type == AppointmentRequestType.Reschedule && date.HasValue
                            && await ScheduleHelper.DoctorIsBookableAsync(_db, a.DoctorId)
                ? await ScheduleHelper.GetOpenSlotsAsync(_db, a.DoctorId, date.Value, a.Id)
                : null;
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeRequest(int id, AppointmentRequestType type, string? reason,
            DateOnly? date, TimeOnly? time)
        {
            var a = await MyAppointmentAsync(id);
            if (a == null) return NotFound();
            if (!Enum.IsDefined(type)) return BadRequest();

            var (r, error) = await ChangeRequestHelper.SubmitAsync(_db, a, UserId, type, reason, date, time);
            if (error != null)
                return Fail(error, nameof(ChangeRequest), new { id, type, date = date?.ToString("yyyy-MM-dd") });

            var what = type == AppointmentRequestType.Reschedule ? "rescheduling" : "cancellation";
            await LogAsync($"Submitted {what} request for appointment #{a.Id}", "AppointmentRequests", r!.Id);
            return Done("Request sent. The appointment is unchanged until the clinic approves it.", nameof(Appointments));
        }

        // ---------------- Own consultation records (CON-4, read-only) ----------------

        public async Task<IActionResult> Records()
        {
            ViewBag.Rows = await _db.ConsultationRecords
                .Include(c => c.Appointment).ThenInclude(a => a.Doctor)
                .Where(c => c.Appointment.PatientId == _patient.Id)
                .OrderByDescending(c => c.ConsultationDate).ToListAsync();
            return View();
        }

        // ---------------- Profile (PAT-6) ----------------

        [HttpGet]
        public IActionResult Profile()
        {
            ViewBag.P = _patient;
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(string fullName, string contactNumber, DateTime birthdate,
            string sex, string address)
        {
            _patient.FullName = (fullName ?? "").Trim();
            _patient.ContactNumber = (contactNumber ?? "").Trim();
            _patient.Birthdate = birthdate.Date;
            _patient.Sex = sex ?? "";
            _patient.Address = (address ?? "").Trim();

            var error = AuthHelper.ValidateModel(_patient);
            if (error == null && birthdate.Date > DateTime.Today) error = "Birthdate cannot be in the future.";
            if (error == null && _patient.Sex != "Male" && _patient.Sex != "Female") error = "Please select a valid sex.";
            if (error != null)
            {
                ViewBag.Error = error;
                ViewBag.P = _patient;
                return View();
            }

            await _db.SaveChangesAsync();
            await LogAsync("Updated own profile", "Patients", _patient.Id);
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
            return Json(AppointmentDetailsHelper.Build(a, "Patient"));
        }
    }
}
