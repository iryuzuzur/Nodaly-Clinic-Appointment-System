using System.ComponentModel.DataAnnotations;

namespace Nodaly_Clinic_Appointment_System.Models.Nodaly
{
    public class Admin
    {
        public int Id { get; set; }

        [Required, StringLength(100)]

        [RegularExpression(@"^\p{L}+( \p{L}+)*$", ErrorMessage = "Name can only contain letters and spaces (no numbers or special characters).")]
        public string FullName { get; set; } = string.Empty;

        [RegularExpression(@"^\d{11}$", ErrorMessage = "Contact number must be exactly 11 digits (numbers only).")]
        public string? ContactNumber { get; set; }

        public int UserId { get; set; }
        public User User { get; set; } = null!;
    }
}
