using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration.UserSecrets;
using Nodaly_Clinic_Appointment_System.Data;
using Nodaly_Clinic_Appointment_System.Helpers;
using Nodaly_Clinic_Appointment_System.Models.Nodaly;
using System.Security.Claims;
using AppUser = Nodaly_Clinic_Appointment_System.Models.Nodaly.User;

namespace Nodaly_Clinic_Appointment_System.Controllers
{
    public class NodalyController : Controller
    {
        private readonly ApplicationDBContext _db;
        private readonly IConfiguration _config;

        // Your sign-up views live in a subfolder, so they need explicit paths
        private const string FormsPath = "~/Views/Nodaly/SignUp Forms/";

        public NodalyController(ApplicationDBContext db, IConfiguration config)
        {
            _db = db;
            _config = config;
        }

        private IActionResult Form(string name) => View(FormsPath + name + ".cshtml");

        // =========================================================
        // SIGN IN
        // =========================================================

        public IActionResult SignInView()
        {
            if (User.Identity?.IsAuthenticated == true &&
                Enum.TryParse<UserRole>(User.FindFirstValue(ClaimTypes.Role), out var role))
            {
                return RedirectToAction(AuthHelper.GetDashboardAction(role));
            }
            return View();
        }

        // Your "Already have an account? Sign In" links point to asp-action="SignIn"
        [HttpGet]
        public IActionResult SignIn() => RedirectToAction(nameof(SignInView));

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> SignIn(string email, string password, bool rememberMe)
        {
            email = AuthHelper.NormalizeEmail(email);

            var user = await _db.Users
                .Include(u => u.Admin)
                .Include(u => u.Clinic)
                .Include(u => u.Doctor)
                .Include(u => u.Patient)
                .FirstOrDefaultAsync(u => u.Email == email);

            string? error = null;

            if (user == null || !AuthHelper.VerifyPassword(user, password ?? ""))
            {
                error = "Invalid email or password.";
            }
            else if (!user.IsActive)
            {
                error = "This account has been deactivated.";
            }
            else if (user.Role == UserRole.Clinic && user.Clinic != null)
            {
                if (user.Clinic.ApplicationStatus == ClinicApplicationStatus.Pending)
                    error = "Your clinic application is still pending admin approval.";
                else if (user.Clinic.ApplicationStatus == ClinicApplicationStatus.Rejected)
                    error = "Your clinic application was rejected.";
            }

            if (error != null)
            {
                ViewBag.Email = email;
                ViewBag.Error = error;
                return View("SignInView");
            }

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                AuthHelper.BuildPrincipal(user!),
                new AuthenticationProperties
                {
                    IsPersistent = rememberMe,
                    ExpiresUtc = rememberMe ? DateTimeOffset.UtcNow.AddDays(14) : null
                });

            return RedirectToAction(AuthHelper.GetDashboardAction(user!.Role));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction(nameof(SignInView));
        }

        // =========================================================
        // SIGN UP - STEP 1 (role dropdown)
        // =========================================================

        [HttpGet]
        public IActionResult SignUp() => Form("SignUpView");

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult SignUp(string role)
        {
            switch (role)
            {
                case "Patient": return RedirectToAction(nameof(SignUpPatient));
                case "Doctor": return RedirectToAction(nameof(SignUpDoctor));
                case "Clinic": return RedirectToAction(nameof(SignUpClinic));
                case "Admin": return RedirectToAction(nameof(SignUpAdmin));
                default:
                    ViewBag.Error = "Please select a role.";
                    return Form("SignUpView");
            }
        }

        // =========================================================
        // SIGN UP - PATIENT
        // =========================================================

        [HttpGet]
        public IActionResult SignUpPatient() => Form("SignUpPatientView");

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> SignUpPatient(string fullName, string email, string contactNumber,
            string password, string confirmPassword, DateTime birthdate, string sex, string address)
        {
            email = AuthHelper.NormalizeEmail(email);

            var error = await CheckAccountAsync(email, password, confirmPassword);
            if (error == null && birthdate.Date > DateTime.Today)
                error = "Birthdate cannot be in the future.";
            if (error == null && sex != "Male" && sex != "Female")
                error = "Please select a valid sex.";
            if (error != null)
            {
                ViewBag.Error = error;
                return Form("SignUpPatientView");
            }

            var user = new AppUser { Email = email, Role = UserRole.Patient };
            user.PasswordHash = AuthHelper.HashPassword(user, password);
            user.Patient = new Patient
            {
                FullName = (fullName ?? "").Trim(),
                Birthdate = birthdate.Date,
                Sex = sex,
                ContactNumber = (contactNumber ?? "").Trim(),
                Address = (address ?? "").Trim()
            };

            return await FinishSignUpAsync(user, user.Patient, "SignUpPatientView",
                "Account created. You can now sign in.");
        }

        // =========================================================
        // SIGN UP - DOCTOR
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> SignUpDoctor()
        {
            await LoadClinicsAsync();
            return Form("SignUpDoctorView");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> SignUpDoctor(string fullName, string email, string contactNumber,
            string password, string confirmPassword, string specialization, string licenseNumber, int clinicId)
        {
            await LoadClinicsAsync();
            email = AuthHelper.NormalizeEmail(email);
            licenseNumber = (licenseNumber ?? "").Trim();

            var error = await CheckAccountAsync(email, password, confirmPassword);
            if (error == null && !await _db.Clinics.AnyAsync(c =>
                    c.Id == clinicId && c.ApplicationStatus == ClinicApplicationStatus.Approved))
                error = "Please select an approved clinic.";
            if (error == null && await _db.Doctors.AnyAsync(d => d.LicenseNumber == licenseNumber))
                error = "That license number is already registered.";
            if (error != null)
            {
                ViewBag.Error = error;
                return Form("SignUpDoctorView");
            }

            var user = new AppUser { Email = email, Role = UserRole.Doctor };
            user.PasswordHash = AuthHelper.HashPassword(user, password);
            user.Doctor = new Doctor
            {
                FullName = (fullName ?? "").Trim(),
                Specialization = (specialization ?? "").Trim(),
                LicenseNumber = licenseNumber,
                ContactNumber = (contactNumber ?? "").Trim(),
                ClinicId = clinicId
            };

            return await FinishSignUpAsync(user, user.Doctor, "SignUpDoctorView",
                "Account created. You can now sign in.");
        }

        // =========================================================
        // SIGN UP - CLINIC (needs admin approval)
        // =========================================================

        [HttpGet]
        public IActionResult SignUpClinic() => Form("SignUpClinic");

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> SignUpClinic(string contactPerson, string email, string contactNumber,
            string password, string confirmPassword, string clinicName, string clinicAddress,
            string businessPermitNumber)
        {
            email = AuthHelper.NormalizeEmail(email);
            businessPermitNumber = (businessPermitNumber ?? "").Trim();

            var error = await CheckAccountAsync(email, password, confirmPassword);
            if (error == null && await _db.Clinics.AnyAsync(c => c.BusinessPermitNumber == businessPermitNumber))
                error = "That business permit number is already registered.";
            if (error != null)
            {
                ViewBag.Error = error;
                return Form("SignUpClinic");
            }

            var user = new AppUser { Email = email, Role = UserRole.Clinic };
            user.PasswordHash = AuthHelper.HashPassword(user, password);
            user.Clinic = new Clinic
            {
                ClinicName = (clinicName ?? "").Trim(),
                ContactPerson = (contactPerson ?? "").Trim(),
                ContactNumber = (contactNumber ?? "").Trim(),
                Address = (clinicAddress ?? "").Trim(),
                BusinessPermitNumber = businessPermitNumber,
                ApplicationStatus = ClinicApplicationStatus.Pending,
                DateApplied = DateTime.UtcNow
            };

            return await FinishSignUpAsync(user, user.Clinic, "SignUpClinic",
                "Application submitted. An administrator must approve it before you can sign in.");
        }

        // =========================================================
        // SIGN UP - ADMIN (needs access code)
        // =========================================================

        [HttpGet]
        public IActionResult SignUpAdmin() => Form("SignUpAdmin");

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> SignUpAdmin(string fullName, string email, string contactNumber,
            string password, string confirmPassword, string adminCode)
        {
            email = AuthHelper.NormalizeEmail(email);

            var configuredCode = _config["AdminAccessCode"];
            string? error = null;

            if (string.IsNullOrWhiteSpace(configuredCode))
                error = "Admin sign up is currently disabled.";
            else if (!AuthHelper.CodesMatch(adminCode, configuredCode))
                error = "Invalid admin access code.";
            else
                error = await CheckAccountAsync(email, password, confirmPassword);

            if (error != null)
            {
                ViewBag.Error = error;
                return Form("SignUpAdmin");
            }

            var user = new AppUser { Email = email, Role = UserRole.Admin };
            user.PasswordHash = AuthHelper.HashPassword(user, password);
            user.Admin = new Admin
            {
                FullName = (fullName ?? "").Trim(),
                ContactNumber = (contactNumber ?? "").Trim()
            };

            return await FinishSignUpAsync(user, user.Admin, "SignUpAdmin",
                "Admin account created. You can now sign in.");
        }

        // =========================================================
        // DASHBOARDS (placeholders - replace with View() once the pages exist)
        // =========================================================

        [Authorize(Roles = "Admin")]
        public IActionResult AdminDashboard() => View("Dashboards/AdminDashboard");

        [Authorize(Roles = "Clinic")]
        public IActionResult ClinicDashboard() => View("Dashboards/ClinicDashboard");

        [Authorize(Roles = "Doctor")]
        public IActionResult DoctorDashboard() => View("Dashboards/DoctorDashboard");

        [Authorize(Roles = "Patient")]
        public IActionResult PatientDashboard() => View("Dashboards/PatientDashboard");

        // =========================================================
        // PRIVATE HELPERS
        // =========================================================

        private async Task<string?> CheckAccountAsync(string email, string? password, string? confirmPassword)
        {
            var pwError = AuthHelper.ValidatePassword(password, confirmPassword);
            if (pwError != null) return pwError;

            if (await _db.Users.AnyAsync(u => u.Email == email))
                return "That email is already registered.";

            return null;
        }

        // Validates, saves the user + profile in one SaveChanges (atomic), and redirects to sign in
        private async Task<IActionResult> FinishSignUpAsync(AppUser user, object profile,
            string formName, string successMessage)
        {
            var error = AuthHelper.ValidateModel(user) ?? AuthHelper.ValidateModel(profile);

            if (error == null)
            {
                try
                {
                    _db.Users.Add(user);
                    await _db.SaveChangesAsync();
                }
                catch (DbUpdateException)
                {
                    error = "Could not create your account. Some details may already be registered.";
                }
            }

            if (error != null)
            {
                ViewBag.Error = error;
                return Form(formName);
            }

            TempData["Success"] = successMessage;
            return RedirectToAction(nameof(SignInView));
        }

        // Fills the clinic dropdown in SignUpDoctorView (approved clinics only)
        private async Task LoadClinicsAsync()
        {
            ViewBag.Clinics = await _db.Clinics
                .Where(c => c.ApplicationStatus == ClinicApplicationStatus.Approved)
                .OrderBy(c => c.ClinicName)
                .Select(c => new SelectListItem(c.ClinicName, c.Id.ToString()))
                .ToListAsync();
        }
    }
}