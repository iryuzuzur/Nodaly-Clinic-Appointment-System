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
    public class NodalyController : AppController
    {
        private readonly IConfiguration _config;

        // Your sign-up views live in a subfolder, so they need explicit paths
        private const string FormsPath = "~/Views/Nodaly/SignUp Forms/";

        public NodalyController(ApplicationDBContext db, IConfiguration config) : base(db)
        {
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
            var maxAttempts = Math.Max(1, _config.GetValue("Lockout:MaxAttempts", 5));
            var lockMinutes = Math.Max(1, _config.GetValue("Lockout:Minutes", 15));

            var user = await _db.Users
                .Include(u => u.Admin)
                .Include(u => u.Clinic)
                .Include(u => u.Doctor).ThenInclude(d => d!.Clinic)
                .Include(u => u.Patient)
                .FirstOrDefaultAsync(u => u.Email == email);

            string? error = null;
            var now = DateTime.UtcNow;

            if (user != null && user.LockoutEnd.HasValue && user.LockoutEnd.Value > now)
            {
                // Locked: refuse even a correct password until the cooldown ends
                var mins = (int)Math.Ceiling((user.LockoutEnd.Value - now).TotalMinutes);
                error = $"Too many failed attempts. Try again in {mins} minute(s).";
            }
            else if (user == null || !AuthHelper.VerifyPassword(user, password ?? ""))
            {
                error = "Invalid email or password.";

                if (user != null)
                {
                    if (user.LockoutEnd.HasValue)   // an old lockout has expired: start counting again
                    {
                        user.LockoutEnd = null;
                        user.FailedLoginAttempts = 0;
                    }

                    user.FailedLoginAttempts++;
                    if (user.FailedLoginAttempts >= maxAttempts)
                    {
                        user.LockoutEnd = now.AddMinutes(lockMinutes);
                        user.FailedLoginAttempts = 0;
                        error = $"Too many failed attempts. Your account is locked for {lockMinutes} minute(s).";
                    }

                    await _db.SaveChangesAsync();
                    await LogAsync(user.LockoutEnd.HasValue
                        ? "Account locked after repeated failed sign-ins"
                        : "Failed sign-in attempt", "Users", user.Id, user.Id);
                }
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
            else if (user.Role == UserRole.Doctor && user.Doctor != null
                     && user.Doctor.ApprovalStatus != DoctorApprovalStatus.Approved)
            {
                error = user.Doctor.ApprovalStatus == DoctorApprovalStatus.Pending
                    ? $"Your registration is still waiting for approval from {user.Doctor.Clinic.ClinicName}."
                    : $"Your registration was declined by {user.Doctor.Clinic.ClinicName}.";
            }

            if (error != null)
            {
                ViewBag.Email = email;
                ViewBag.Error = error;
                return View("SignInView");
            }

            if (user!.FailedLoginAttempts != 0 || user.LockoutEnd != null)
            {
                user.FailedLoginAttempts = 0;
                user.LockoutEnd = null;
                await _db.SaveChangesAsync();
            }

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                AuthHelper.BuildPrincipal(user),
                new AuthenticationProperties
                {
                    IsPersistent = rememberMe,
                    ExpiresUtc = rememberMe ? DateTimeOffset.UtcNow.AddDays(14) : null
                });

            await LogAsync("Signed in", "Users", user.Id, user.Id);
            return RedirectToAction(AuthHelper.GetDashboardAction(user.Role));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            if (User.Identity?.IsAuthenticated == true)
                await LogAsync("Signed out", "Users", UserId, UserId);

            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction(nameof(SignInView));
        }

        // =========================================================
        // FORCED PASSWORD CHANGE AFTER ADMIN RESET (SRS ADM-4)
        // =========================================================

        [Authorize, HttpGet]
        public IActionResult ChangePassword()
        {
            if (!User.HasClaim("MustChangePassword", "true")) return ToDashboard();
            return View();
        }

        [Authorize, HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(string newPassword, string confirmPassword)
        {
            if (!User.HasClaim("MustChangePassword", "true")) return ToDashboard();

            var error = AuthHelper.ValidatePassword(newPassword, confirmPassword);
            if (error != null)
            {
                ViewBag.Error = error;
                return View();
            }

            var user = await _db.Users
                .Include(u => u.Admin).Include(u => u.Clinic)
                .Include(u => u.Doctor).Include(u => u.Patient)
                .FirstOrDefaultAsync(u => u.Id == UserId);
            if (user == null) return RedirectToAction(nameof(SignInView));

            user.PasswordHash = AuthHelper.HashPassword(user, newPassword);
            user.MustChangePassword = false;
            await _db.SaveChangesAsync();
            await LogAsync("Changed temporary password", "Users", user.Id, user.Id);

            // Re-issue the cookie without the MustChangePassword claim, keeping the same session settings
            var auth = await HttpContext.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                AuthHelper.BuildPrincipal(user),
                auth.Properties ?? new AuthenticationProperties());

            TempData["Success"] = "Your password was changed.";
            return ToDashboard();
        }

        private IActionResult ToDashboard() =>
            Enum.TryParse<UserRole>(User.FindFirstValue(ClaimTypes.Role), out var role)
                ? RedirectToAction(AuthHelper.GetDashboardAction(role))
                : RedirectToAction(nameof(SignInView));

        // =========================================================
        // FORGOT PASSWORD (recovery code, no email or SMS)
        // =========================================================

        [HttpGet]
        public IActionResult ForgotPassword() =>
            User.Identity?.IsAuthenticated == true ? ToDashboard() : View();

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(string email, string recoveryCode,
            string newPassword, string confirmPassword)
        {
            email = AuthHelper.NormalizeEmail(email);
            ViewBag.Email = email;

            IActionResult Reject(string message)
            {
                ViewBag.Error = message;
                return View("ForgotPassword");
            }

            // Same message for every account/code problem, so it does not reveal which emails exist
            const string invalid = "The email or recovery code is incorrect.";

            if (email.Length == 0 || string.IsNullOrWhiteSpace(recoveryCode))
                return Reject("Enter your email address and recovery code.");

            var passwordError = AuthHelper.ValidatePassword(newPassword, confirmPassword);
            if (passwordError != null) return Reject(passwordError);

            var max = Math.Max(1, _config.GetValue("PasswordRecovery:MaxAttempts", 5));
            var minutes = Math.Max(1, _config.GetValue("PasswordRecovery:WindowMinutes", 15));
            var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

            if (!PasswordRecoveryHelper.TryAttempt(max, TimeSpan.FromMinutes(minutes), out var firstBlock,
                    "ip:" + ip, "email:" + email))
            {
                if (firstBlock)   // log once per block, not on every retry
                    await LogAsync("Password reset blocked: too many attempts", "Users");
                return Reject($"Too many reset attempts. Try again in {minutes} minute(s).");
            }

            var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email);

            // Accounts with no code (NULL) cannot be reset this way
            if (user == null || !user.IsActive || string.IsNullOrEmpty(user.RecoveryCode)
                || !AuthHelper.CodesMatch(recoveryCode.Trim(), user.RecoveryCode))
            {
                await LogAsync("Failed password reset attempt", "Users", user?.Id, user?.Id);
                return Reject(invalid);
            }

            // Changing the hash also ends every existing session (see SessionGuard)
            user.PasswordHash = AuthHelper.HashPassword(user, newPassword);
            user.MustChangePassword = false;
            user.FailedLoginAttempts = 0;
            user.LockoutEnd = null;
            await LogAsync("Password reset with recovery code", "Users", user.Id, user.Id);   // also saves the user

            TempData["Success"] = "Your password was reset. Sign in with your new password.";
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

            var user = new AppUser { Email = email, Role = UserRole.Patient, RecoveryCode = AuthHelper.NewRecoveryCode() };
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

            var user = new AppUser { Email = email, Role = UserRole.Doctor, RecoveryCode = AuthHelper.NewRecoveryCode() };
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
                "Account created. The clinic you selected must accept your registration before you can sign in.");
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

            var user = new AppUser { Email = email, Role = UserRole.Clinic, RecoveryCode = AuthHelper.NewRecoveryCode() };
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

            var user = new AppUser { Email = email, Role = UserRole.Admin, RecoveryCode = AuthHelper.NewRecoveryCode() };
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
        // DASHBOARDS (kept so existing redirects still work; the pages live in the role controllers)
        // =========================================================

        [Authorize(Roles = "Admin")]
        public IActionResult AdminDashboard() => RedirectToAction("Dashboard", "Admin");

        [Authorize(Roles = "Clinic")]
        public IActionResult ClinicDashboard() => RedirectToAction("Dashboard", "Clinic");

        [Authorize(Roles = "Doctor")]
        public IActionResult DoctorDashboard() => RedirectToAction("Dashboard", "Doctor");

        [Authorize(Roles = "Patient")]
        public IActionResult PatientDashboard() => RedirectToAction("Dashboard", "Patient");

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

            await LogAsync($"New {user.Role} account registered", "Users", user.Id, user.Id);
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