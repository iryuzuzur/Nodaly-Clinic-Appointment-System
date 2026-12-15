using System.ComponentModel.DataAnnotations;

namespace Nodaly_Clinic_Appointment_System.Models.Nodaly
{
    public enum UserRole
    {
        Admin,
        Clinic,
        Doctor,
        Patient
    }

    public class User
    {
        public int Id { get; set; }

        [Required, EmailAddress, StringLength(150)]
        public string Email { get; set; } = string.Empty;

        [Required, StringLength(255)]
        public string PasswordHash { get; set; } = string.Empty;

        [Required]
        public UserRole Role { get; set; }

        public bool IsActive { get; set; } = true;

        // Sign-in lockout (see SQL/dbsetup_proposed_changes.sql)
        public int FailedLoginAttempts { get; set; }
        public DateTime? LockoutEnd { get; set; }

        // Set when an admin resets the password (SRS ADM-4); cleared once the user picks a new one
        public bool MustChangePassword { get; set; }

        // Forgot Password code, handed out by authorized personnel. NULL on older accounts.
        [StringLength(32)]
        public string? RecoveryCode { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // One profile per user, depending on Role
        public Admin? Admin { get; set; }
        public Clinic? Clinic { get; set; }
        public Doctor? Doctor { get; set; }
        public Patient? Patient { get; set; }
    }
}
