using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using Nodaly_Clinic_Appointment_System.Data;
using Nodaly_Clinic_Appointment_System.Helpers;
using Nodaly_Clinic_Appointment_System.Models.Nodaly;
using AppUser = Nodaly_Clinic_Appointment_System.Models.Nodaly.User;

namespace Nodaly_Clinic_Appointment_System.Controllers
{
    // Clinic (the SRS "Clinic Staff"): approves its doctors, sets schedules, handles appointment
    // requests, manages patient records. May view (never edit) consultation records of its own
    // doctors' appointments; every such view is logged.
    [Authorize(Roles = "Clinic")]
    public class ClinicController : AppController
    {
        private readonly IConfiguration _config;
        private Clinic _clinic = null!;

        public ClinicController(ApplicationDBContext db, IConfiguration config) : base(db)
        {
            _config = config;
        }

        private int SlotMinutes => _config.GetValue("Scheduling:SlotMinutes", ScheduleHelper.DefaultSlotMinutes);

        public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            int.TryParse(context.HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid);
            var clinic = await _db.Clinics.Include(c => c.User).FirstOrDefaultAsync(c => c.UserId == uid);
            if (clinic == null || clinic.ApplicationStatus != ClinicApplicationStatus.Approved)
            {
                context.Result = new ForbidResult();
                return;
            }
            _clinic = clinic;
            await next();
        }

        private IQueryable<Appointment> ClinicAppointments() =>
            _db.Appointments.Where(a => a.Doctor.ClinicId == _clinic.Id);

        private Task<Appointment?> OwnAppointmentAsync(int id) =>
            _db.Appointments.Include(a => a.Doctor).Include(a => a.Patient)
                .FirstOrDefaultAsync(a => a.Id == id && a.Doctor.ClinicId == _clinic.Id);

        // Patients with an appointment at this clinic
        private IQueryable<Patient> ClinicPatients() =>
            _db.Patients.Where(p => p.Appointments.Any(a => a.Doctor.ClinicId == _clinic.Id));

        // ---------------- Dashboard ----------------

        public async Task<IActionResult> Dashboard()
        {
            var today = DateOnly.FromDateTime(DateTime.Now);
            var appts = ClinicAppointments();

            ViewBag.Clinic = _clinic;
            ViewBag.StatusCounts = await appts.GroupBy(a => a.Status)
                .Select(g => new { g.Key, N = g.Count() })
                .ToDictionaryAsync(x => x.Key, x => x.N);
            ViewBag.TodayCount = await appts.CountAsync(a => a.AppointmentDate == today && a.Status == AppointmentStatus.Approved);
            ViewBag.Doctors = await _db.Doctors.CountAsync(d => d.ClinicId == _clinic.Id && d.ApprovalStatus == DoctorApprovalStatus.Approved);
            ViewBag.PendingDoctors = await _db.Doctors.CountAsync(d => d.ClinicId == _clinic.Id && d.ApprovalStatus == DoctorApprovalStatus.Pending);
            ViewBag.Patients = await ClinicPatients().CountAsync(p => p.User.IsActive);
            ViewBag.ChangeRequests = await _db.AppointmentRequests.CountAsync(r => r.Status == RequestStatus.Pending
                && r.Appointment.Doctor.ClinicId == _clinic.Id);
            ViewBag.TodayList = await appts.Include(a => a.Patient).Include(a => a.Doctor)
                .Where(a => a.AppointmentDate == today && a.Status == AppointmentStatus.Approved)
                .OrderBy(a => a.AppointmentTime).Take(8).ToListAsync();
            return View();
        }

        // ---------------- Notifications ----------------

        public async Task<IActionResult> Notifications()
        {
            var model = await NotificationHelper.BuildAsync(_db, "Clinic", UserId,
                NotificationHelper.LastSeen(Request, UserId));
            NotificationHelper.MarkSeen(Response, UserId);
            return View(model);
        }

        // ---------------- Appointment requests ----------------

        public async Task<IActionResult> Requests(string? status, string? q)
        {
            var query = ClinicAppointments().Include(a => a.Patient).Include(a => a.Doctor).AsQueryable();
            if (Enum.TryParse<AppointmentStatus>(status, out var s)) query = query.Where(a => a.Status == s);
            if (!string.IsNullOrWhiteSpace(q))
                query = query.Where(a => a.Patient.FullName.Contains(q) || a.Doctor.FullName.Contains(q));

            ViewBag.Rows = await query.OrderByDescending(a => a.CreatedAt).Take(200).ToListAsync();
            ViewBag.Status = status;
            ViewBag.Q = q;
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id)
        {
            var a = await OwnAppointmentAsync(id);
            if (a == null) return NotFound();
            if (a.Status != AppointmentStatus.Pending)    // TRK-5
                return Fail("Only pending appointments can be approved.", BackTo(nameof(Requests)));

            if (a.AppointmentDate.ToDateTime(a.AppointmentTime) < DateTime.Now)
                return Fail("That time has passed. Reschedule or cancel it instead.", BackTo(nameof(Requests)));

            if (a.Doctor.ApprovalStatus != DoctorApprovalStatus.Approved)
                return Fail("That doctor is no longer affiliated with your clinic. Cancel the appointment instead.", BackTo(nameof(Requests)));

            a.Status = AppointmentStatus.Approved;
            a.ApprovedByClinicId = _clinic.Id;
            await _db.SaveChangesAsync();
            await LogAsync($"Approved appointment #{a.Id}", "Appointments", a.Id);
            return Done("Appointment approved.", BackTo(nameof(Requests)));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var a = await OwnAppointmentAsync(id);
            if (a == null) return NotFound();
            if (a.Status != AppointmentStatus.Pending && a.Status != AppointmentStatus.Approved)
                return Fail("Only pending or approved appointments can be cancelled.", BackTo(nameof(Requests)));

            a.Status = AppointmentStatus.Cancelled;
            var closed = await ChangeRequestHelper.CloseOpenAsync(_db, a, UserId, "The clinic cancelled the appointment.");
            await _db.SaveChangesAsync();
            foreach (var r in closed)
                await LogAsync($"Closed appointment change request #{r.Id}", "AppointmentRequests", r.Id);
            await LogAsync($"Cancelled appointment #{a.Id}", "Appointments", a.Id);
            return Done("Appointment cancelled.", BackTo(nameof(Requests)));
        }

        [HttpGet]
        public async Task<IActionResult> Reschedule(int id, DateOnly? date)
        {
            var a = await OwnAppointmentAsync(id);
            if (a == null) return NotFound();
            if (a.Status != AppointmentStatus.Pending && a.Status != AppointmentStatus.Approved)
                return Fail("Only pending or approved appointments can be rescheduled.", nameof(Requests));

            ViewBag.Appt = a;
            ViewBag.Date = date;
            ViewBag.Slots = date.HasValue
                ? await ScheduleHelper.GetOpenSlotsAsync(_db, a.DoctorId, date.Value, a.Id)
                : null;
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Reschedule(int id, DateOnly date, TimeOnly time)
        {
            var a = await OwnAppointmentAsync(id);
            if (a == null) return NotFound();
            if (a.Status != AppointmentStatus.Pending && a.Status != AppointmentStatus.Approved)
                return Fail("Only pending or approved appointments can be rescheduled.", nameof(Requests));

            var error = await ScheduleHelper.RescheduleAsync(_db, a, date, time);
            if (error != null) return Fail(error, nameof(Reschedule), new { id, date = date.ToString("yyyy-MM-dd") });

            var closed = await ChangeRequestHelper.CloseOpenAsync(_db, a, UserId, "The clinic rescheduled the appointment.");
            await _db.SaveChangesAsync();
            foreach (var r in closed)
                await LogAsync($"Closed appointment change request #{r.Id}", "AppointmentRequests", r.Id);

            await LogAsync($"Rescheduled appointment #{a.Id} to {date:yyyy-MM-dd} {time:HH:mm}", "Appointments", a.Id);
            return Done("Appointment rescheduled.", nameof(Requests));
        }

        // ---------------- Walk-in booking ----------------

        [HttpGet]
        public async Task<IActionResult> Book(int? patientId, int? doctorId, DateOnly? date, string? find, bool openNew = false)
        {
            // Coming back from a failed "new patient" form: reopen it with what was typed
            if (openNew)
            {
                ViewBag.OpenNew = true;
                ViewBag.NewPatient = new Dictionary<string, string>
                {
                    ["fullName"] = TempData["np_fullName"] as string ?? "",
                    ["email"] = TempData["np_email"] as string ?? "",
                    ["contactNumber"] = TempData["np_contactNumber"] as string ?? "",
                    ["birthdate"] = TempData["np_birthdate"] as string ?? "",
                    ["sex"] = TempData["np_sex"] as string ?? "",
                    ["address"] = TempData["np_address"] as string ?? ""
                };
            }

            if (!string.IsNullOrWhiteSpace(find))
            {
                var key = find.Trim().TrimStart('#');
                var email = AuthHelper.NormalizeEmail(key);
                int.TryParse(key, out var pid);
                patientId = await _db.Patients.Where(p => p.User.IsActive && (p.Id == pid || p.User.Email == email))
                    .Select(p => (int?)p.Id).FirstOrDefaultAsync();
                if (patientId == null) TempData["Error"] = "No active patient has that ID or email.";
            }
            await LoadBookingAsync(patientId, doctorId, date);
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Book(int patientId, int doctorId, DateOnly date, TimeOnly time,
            string? reason, bool approveNow)
        {
            var patientOk = await _db.Patients.AnyAsync(p => p.Id == patientId && p.User.IsActive);
            var doctorOk = await _db.Doctors.AnyAsync(d => d.Id == doctorId && d.ClinicId == _clinic.Id);

            string? error = !patientOk ? "Please select a patient."
                          : !doctorOk ? "Please select one of your doctors."
                          : null;
            Appointment? appt = null;
            if (error == null)
                (appt, error) = await ScheduleHelper.BookAsync(_db, patientId, doctorId, date, time, reason,
                    approveNow ? _clinic.Id : null);

            if (error != null)
            {
                TempData["Error"] = error;
                return RedirectToAction(nameof(Book), new { patientId, doctorId, date = date.ToString("yyyy-MM-dd") });
            }

            await LogAsync($"Booked walk-in appointment #{appt!.Id}", "Appointments", appt.Id);
            return Done("Appointment booked.", nameof(Requests));
        }

        private async Task LoadBookingAsync(int? patientId, int? doctorId, DateOnly? date)
        {
            ViewBag.Patients = await _db.Patients.Where(p => p.User.IsActive && (p.Id == patientId
                || p.Appointments.Any(a => a.Doctor.ClinicId == _clinic.Id))).OrderBy(p => p.FullName).ToListAsync();
            ViewBag.Doctors = await _db.Doctors.Include(d => d.Clinic)
                .Where(d => d.ClinicId == _clinic.Id && d.ApprovalStatus == DoctorApprovalStatus.Approved && d.User.IsActive)
                .OrderBy(d => d.FullName).ToListAsync();
            ViewBag.PatientId = patientId;
            ViewBag.DoctorId = doctorId;
            ViewBag.Date = date;
            ViewBag.Slots = null;
            if (doctorId.HasValue && date.HasValue)
            {
                ViewBag.Slots = await ScheduleHelper.GetOpenSlotsAsync(_db, doctorId.Value, date.Value);
            }
            if (doctorId.HasValue)
            {
                var view = await ScheduleHelper.GetPublicViewAsync(_db, doctorId.Value);
                ViewBag.Schedules = view.Schedules;
                ViewBag.Blocks = view.Blocks;
            }
        }

        // ---------------- Patients (PAT-1..PAT-5, BR-7) ----------------

        public async Task<IActionResult> Patients(string? q)
        {
            var query = ClinicPatients().Include(p => p.User).AsQueryable();
            if (!string.IsNullOrWhiteSpace(q))
                query = query.Where(p => p.FullName.Contains(q) || p.Id.ToString() == q);

            ViewBag.Rows = await query.OrderBy(p => p.FullName).Take(300).ToListAsync();
            ViewBag.Q = q;
            return View();
        }

        [HttpGet]
        public IActionResult PatientCreate()
        {
            ViewBag.Mode = "Create";
            return View("PatientForm");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> PatientCreate(string fullName, string email, string contactNumber,
            string password, DateTime birthdate, string sex, string address, bool fromBooking = false)
        {
            email = AuthHelper.NormalizeEmail(email);
            var error = AuthHelper.ValidatePassword(password, password);
            if (error == null && await _db.Users.AnyAsync(u => u.Email == email)) error = "That email is already registered.";
            if (error == null && birthdate.Date > DateTime.Today) error = "Birthdate cannot be in the future.";
            if (error == null && sex != "Male" && sex != "Female") error = "Please select a valid sex.";

            var user = new AppUser { Email = email, Role = UserRole.Patient, RecoveryCode = AuthHelper.NewRecoveryCode() };
            user.PasswordHash = AuthHelper.HashPassword(user, password ?? "");
            var patient = new Patient
            {
                FullName = (fullName ?? "").Trim(),
                Birthdate = birthdate.Date,
                Sex = sex ?? "",
                ContactNumber = (contactNumber ?? "").Trim(),
                Address = (address ?? "").Trim()
            };
            user.Patient = patient;

            error ??= AuthHelper.ValidateModel(user) ?? AuthHelper.ValidateModel(patient);
            if (error == null)
            {
                try
                {
                    _db.Users.Add(user);
                    await _db.SaveChangesAsync();
                }
                catch (DbUpdateException)
                {
                    error = "Could not save the patient. Some details may already be registered.";
                }
            }

            if (error != null)
            {
                // Started from the booking page: go back there and reopen the popup instead of leaving the booking
                if (fromBooking)
                {
                    TempData["Error"] = error;
                    TempData["np_fullName"] = patient.FullName;
                    TempData["np_email"] = email ?? "";
                    TempData["np_contactNumber"] = patient.ContactNumber;
                    TempData["np_birthdate"] = birthdate == default ? "" : birthdate.ToString("yyyy-MM-dd");
                    TempData["np_sex"] = patient.Sex;
                    TempData["np_address"] = patient.Address;
                    return RedirectToAction(nameof(Book), new { openNew = true });
                }

                ViewBag.Mode = "Create";
                ViewBag.Error = error;
                ViewBag.P = patient;
                ViewBag.Email = email;
                return View("PatientForm");
            }

            await LogAsync($"Added patient record #{patient.Id}", "Patients", patient.Id);
            return Done(fromBooking
                    ? "Patient account created. Share the temporary password with the patient, then continue the booking."
                    : "Patient added. Share the temporary password, then book their visit.",
                nameof(Book), new { patientId = patient.Id });
        }

        [HttpGet]
        public async Task<IActionResult> PatientEdit(int id)
        {
            var p = await ClinicPatients().Include(x => x.User).FirstOrDefaultAsync(x => x.Id == id);
            if (p == null) return NotFound();
            ViewBag.Mode = "Edit";
            ViewBag.P = p;
            ViewBag.Email = p.User.Email;
            return View("PatientForm");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> PatientEdit(int id, string fullName, string contactNumber,
            DateTime birthdate, string sex, string address)
        {
            var p = await ClinicPatients().Include(x => x.User).FirstOrDefaultAsync(x => x.Id == id);
            if (p == null) return NotFound();

            p.FullName = (fullName ?? "").Trim();
            p.ContactNumber = (contactNumber ?? "").Trim();
            p.Birthdate = birthdate.Date;
            p.Sex = sex ?? "";
            p.Address = (address ?? "").Trim();

            var error = AuthHelper.ValidateModel(p);
            if (error == null && birthdate.Date > DateTime.Today) error = "Birthdate cannot be in the future.";
            if (error == null && p.Sex != "Male" && p.Sex != "Female") error = "Please select a valid sex.";
            if (error != null)
            {
                ViewBag.Mode = "Edit";
                ViewBag.Error = error;
                ViewBag.P = p;
                ViewBag.Email = p.User.Email;
                return View("PatientForm");
            }

            await _db.SaveChangesAsync();
            await LogAsync($"Updated patient record #{p.Id}", "Patients", p.Id);
            return Done("Patient record updated.", nameof(Patients));
        }

        // ---------------- Doctors: approval + schedules ----------------

        public async Task<IActionResult> Doctors()
        {
            ViewBag.Rows = await _db.Doctors.Include(d => d.User).Include(d => d.Schedules)
                .Where(d => d.ClinicId == _clinic.Id)
                .OrderBy(d => d.ApprovalStatus).ThenBy(d => d.FullName).ToListAsync();
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> DoctorDecision(int id, string decision)
        {
            var d = await _db.Doctors.FirstOrDefaultAsync(x => x.Id == id && x.ClinicId == _clinic.Id);
            if (d == null) return NotFound();

            // Removing a pending application rejects it; removing an accepted doctor ends the affiliation
            DoctorApprovalStatus? target = decision switch
            {
                "Approve" => DoctorApprovalStatus.Approved,
                "Remove" when d.ApprovalStatus == DoctorApprovalStatus.Pending => DoctorApprovalStatus.Rejected,
                "Remove" when d.ApprovalStatus == DoctorApprovalStatus.Approved => DoctorApprovalStatus.Removed,
                _ => null
            };
            if (target == null || d.ApprovalStatus == target)
                return Fail("Nothing to change for that doctor.", BackTo(nameof(Doctors)));

            d.ApprovalStatus = target.Value;

            var affected = 0;
            if (target == DoctorApprovalStatus.Removed)
            {
                var today = DateOnly.FromDateTime(DateTime.Now);
                affected = await _db.Appointments.CountAsync(a => a.DoctorId == d.Id && a.AppointmentDate >= today
                    && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved));
                if (affected > 0)
                    ChangeRequestHelper.Notify(_db, UserId,
                        $"{affected} upcoming appointment(s) with {d.FullName} need review after removal.", "Requests");

                var emails = await _db.EmailChangeRequests
                    .Where(r => r.UserId == d.UserId && r.Status == RequestStatus.Pending).ToListAsync();
                foreach (var r in emails)
                {
                    r.Status = RequestStatus.Rejected;
                    if (r.ClinicStatus == RequestStatus.Pending) r.ClinicStatus = RequestStatus.Rejected;
                }
            }
            await _db.SaveChangesAsync();

            var action = target switch
            {
                DoctorApprovalStatus.Approved => $"Approved doctor registration: {d.FullName}",
                DoctorApprovalStatus.Rejected => $"Rejected doctor registration: {d.FullName}",
                _ => $"Removed doctor from clinic: {d.FullName} ({affected} upcoming appointment(s) to review)"
            };
            await LogAsync(action, "Doctors", d.Id);

            var message = target switch
            {
                DoctorApprovalStatus.Approved => $"{d.FullName} was approved.",
                DoctorApprovalStatus.Rejected => $"{d.FullName}'s application was removed.",
                _ => $"{d.FullName} was removed. {affected} upcoming appointment(s) need your review."
            };
            return Done(message, BackTo(nameof(Doctors)));
        }

        // ---------------- Patient change requests + doctor email changes ----------------

        public async Task<IActionResult> ChangeRequests()
        {
            ViewBag.Rows = await _db.AppointmentRequests
                .Include(r => r.Appointment).ThenInclude(a => a.Patient)
                .Include(r => r.Appointment).ThenInclude(a => a.Doctor)
                .Where(r => r.Appointment.Doctor.ClinicId == _clinic.Id)
                .OrderByDescending(r => r.Status == RequestStatus.Pending).ThenByDescending(r => r.CreatedAt).Take(200).ToListAsync();
            ViewBag.EmailRows = await _db.EmailChangeRequests
                .Include(r => r.User).ThenInclude(u => u.Doctor)
                .Where(r => r.ClinicId == _clinic.Id)
                .OrderByDescending(r => r.CreatedAt).Take(100).ToListAsync();
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ReviewChange(int id, string decision)
        {
            if (decision != "Approve" && decision != "Reject") return BadRequest();
            var approve = decision == "Approve";

            var (r, error) = await ChangeRequestHelper.ReviewAsync(_db, id, _clinic.Id, UserId, approve);
            if (error != null) return Fail(error, BackTo(nameof(ChangeRequests)));

            var what = r!.Type == AppointmentRequestType.Reschedule ? "rescheduling" : "cancellation";
            await LogAsync($"{(approve ? "Approved" : "Rejected")} {what} request for appointment #{r.AppointmentId}",
                "AppointmentRequests", r.Id);
            return Done($"Request {(approve ? "approved" : "rejected")}.", BackTo(nameof(ChangeRequests)));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ReviewEmail(int id, string decision)
        {
            if (decision != "Approve" && decision != "Reject") return BadRequest();
            var approve = decision == "Approve";

            var (r, error) = await EmailChangeHelper.ClinicReviewAsync(_db, id, _clinic.Id, UserId, approve);
            if (error != null) return Fail(error, BackTo(nameof(ChangeRequests)));

            await LogAsync($"Clinic {(approve ? "approved" : "rejected")} email change request #{r!.Id}", "EmailChangeRequests", r.Id);
            return Done(approve ? "Approved. It now goes to the admin." : "Request rejected.", BackTo(nameof(ChangeRequests)));
        }

        public async Task<IActionResult> Schedule(int id)
        {
            var d = await _db.Doctors.Include(x => x.Schedules).Include(x => x.ScheduleBlocks)
                .FirstOrDefaultAsync(x => x.Id == id && x.ClinicId == _clinic.Id);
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
            var d = await _db.Doctors.FirstOrDefaultAsync(x => x.Id == doctorId && x.ClinicId == _clinic.Id);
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
                .FirstOrDefaultAsync(x => x.Id == id && x.Doctor.ClinicId == _clinic.Id);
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
                .FirstOrDefaultAsync(x => x.Id == id && x.Doctor.ClinicId == _clinic.Id);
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
            var d = await _db.Doctors.FirstOrDefaultAsync(x => x.Id == doctorId && x.ClinicId == _clinic.Id);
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
                .FirstOrDefaultAsync(x => x.Id == id && x.Doctor.ClinicId == _clinic.Id);
            if (b == null) return NotFound();

            var doctorId = b.DoctorId;
            _db.DoctorScheduleBlocks.Remove(b);
            await _db.SaveChangesAsync();
            await LogAsync($"Removed a blocked period of {b.Doctor.FullName}", "DoctorScheduleBlocks", id);
            return Done("Blocked period removed.", nameof(Schedule), new { id = doctorId });
        }

        // ---------------- Profile ----------------
        // Owner email (the login) and the business permit number are read-only.

        [HttpGet]
        public IActionResult Profile()
        {
            ViewBag.C = _clinic;
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(string clinicName, string address, string owner, string contactNumber)
        {
            _clinic.ClinicName = (clinicName ?? "").Trim();
            _clinic.Address = (address ?? "").Trim();
            _clinic.ContactPerson = (owner ?? "").Trim();
            _clinic.ContactNumber = (contactNumber ?? "").Trim();

            var error = AuthHelper.ValidateModel(_clinic);
            if (error != null)
            {
                ViewBag.Error = error;
                ViewBag.C = _clinic;
                return View();
            }

            await _db.SaveChangesAsync();
            await LogAsync("Updated own profile", "Clinics", _clinic.Id);
            return Done("Profile updated.", nameof(Profile));
        }

        // ---------------- Appointment details popup ----------------

        [HttpGet]
        public async Task<IActionResult> AppointmentDetails(int id)
        {
            var a = await ClinicAppointments()
                .Include(x => x.Patient)
                .Include(x => x.Doctor).ThenInclude(d => d.Clinic)
                .Include(x => x.ApprovedByClinic)
                .Include(x => x.Consultation)
                .FirstOrDefaultAsync(x => x.Id == id);
            if (a == null) return NotFound();
            if (a.Consultation != null)
                await LogAsync($"Clinic viewed consultation record of appointment #{a.Id}",
                    "ConsultationRecords", a.Consultation.Id);
            Response.Headers.CacheControl = "no-store";
            return Json(AppointmentDetailsHelper.Build(a, "Clinic"));
        }

        // ---------------- Profile popup (doctors and patients) ----------------

        // Details of one of this clinic's own doctors or patients. No recovery code and no security details.
        [HttpGet]
        public async Task<IActionResult> UserProfile(int id)
        {
            var u = await _db.Users
                .Include(x => x.Patient)
                .Include(x => x.Doctor).ThenInclude(d => d.Clinic)
                .FirstOrDefaultAsync(x => x.Id == id);
            if (u == null) return NotFound();

            var ownDoctor = u.Doctor != null && u.Doctor.ClinicId == _clinic.Id;
            var ownPatient = u.Patient != null && await ClinicPatients().AnyAsync(p => p.Id == u.Patient.Id);
            if (!ownDoctor && !ownPatient) return NotFound();

            Response.Headers.CacheControl = "no-store";
            return Json(UserProfileHelper.Build(u, forAdmin: false));
        }
    }
}
