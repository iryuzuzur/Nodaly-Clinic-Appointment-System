using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Nodaly_Clinic_Appointment_System.Models.Nodaly;

namespace Nodaly_Clinic_Appointment_System.Helpers
{
    public static class AuthHelper
    {
        private static readonly PasswordHasher<User> Hasher = new();

        public static string NormalizeEmail(string? email)
            => (email ?? "").Trim().ToLowerInvariant();

        public static string HashPassword(User user, string password)
            => Hasher.HashPassword(user, password);

        public static bool VerifyPassword(User user, string password)
            => Hasher.VerifyHashedPassword(user, user.PasswordHash, password)
               != PasswordVerificationResult.Failed;

        // Random temporary password for admin resets (SRS ADM-4); 12 chars, no look-alike characters
        public static string GenerateTemporaryPassword(int length = 12)
        {
            const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnpqrstuvwxyz23456789";
            var sb = new StringBuilder(length);
            for (int i = 0; i < length; i++)
                sb.Append(chars[RandomNumberGenerator.GetInt32(chars.Length)]);
            return sb.ToString();
        }

        // 16 random characters, same alphabet as temporary passwords
        public static string NewRecoveryCode() => GenerateTemporaryPassword(16);

        public static string? ValidatePassword(string? password, string? confirmPassword)
        {
            if (string.IsNullOrWhiteSpace(password) || password.Length < 8)
                return "Password must be at least 8 characters.";
            if (password != confirmPassword)
                return "Passwords do not match.";
            return null;
        }

        // Runs the [Required], [StringLength], [Phone], [EmailAddress] attributes on your models
        public static string? ValidateModel(object model)
        {
            var results = new List<ValidationResult>();
            return Validator.TryValidateObject(model, new ValidationContext(model), results, true)
                ? null
                : results[0].ErrorMessage;
        }

        // Constant-time comparison for the admin access code
        public static bool CodesMatch(string? a, string? b)
        {
            var hashA = SHA256.HashData(Encoding.UTF8.GetBytes(a ?? ""));
            var hashB = SHA256.HashData(Encoding.UTF8.GetBytes(b ?? ""));
            return CryptographicOperations.FixedTimeEquals(hashA, hashB);
        }

        public static string GetDisplayName(User user) => user.Role switch
        {
            UserRole.Admin => user.Admin?.FullName,
            UserRole.Clinic => user.Clinic?.ClinicName,
            UserRole.Doctor => user.Doctor?.FullName,
            UserRole.Patient => user.Patient?.FullName,
            _ => null
        } ?? user.Email;

        public static string GetDashboardAction(UserRole role) => role switch
        {
            UserRole.Admin => "AdminDashboard",
            UserRole.Clinic => "ClinicDashboard",
            UserRole.Doctor => "DoctorDashboard",
            _ => "PatientDashboard"
        };

        public const string PasswordStampClaim = "PasswordStamp";

        // Changes whenever the password changes; a cookie with an old stamp is no longer accepted
        public static string PasswordStamp(string passwordHash)
            => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(passwordHash)))[..16];

        public static ClaimsPrincipal BuildPrincipal(User user)
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new(ClaimTypes.Email, user.Email),
                new(ClaimTypes.Name, GetDisplayName(user)),
                new(ClaimTypes.Role, user.Role.ToString()),
                new(PasswordStampClaim, PasswordStamp(user.PasswordHash))
            };
            if (user.MustChangePassword)
                claims.Add(new Claim("MustChangePassword", "true"));
            return new ClaimsPrincipal(
                new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
        }
    }
}