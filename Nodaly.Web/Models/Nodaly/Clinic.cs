using System.ComponentModel.DataAnnotations;
using System.Numerics;

namespace Nodaly_Clinic_Appointment_System.Models.Nodaly
{
    public enum ClinicApplicationStatus
    {
        Pending,
        Approved,
        Rejected
    }

    public class Clinic
    {
        public int Id { get; set; }

        [Required, StringLength(150)]
        public string ClinicName { get; set; } = string.Empty;

        [Required, StringLength(100)]

        [RegularExpression(@"^\p{L}+( \p{L}+)*$", ErrorMessage = "Name can only contain letters and spaces (no numbers or special characters).")]
        public string ContactPerson { get; set; } = string.Empty;

        [Required]
        [RegularExpression(@"^\d{11}$", ErrorMessage = "Contact number must be exactly 11 digits (numbers only).")]
        public string ContactNumber { get; set; } = string.Empty;

        [Required, StringLength(250)]
        public string Address { get; set; } = string.Empty;

        [Required, StringLength(50)]
        public string BusinessPermitNumber { get; set; } = string.Empty;

        public ClinicApplicationStatus ApplicationStatus { get; set; } = ClinicApplicationStatus.Pending;

        public DateTime DateApplied { get; set; } = DateTime.UtcNow;
        public DateTime? DateReviewed { get; set; }

        public int UserId { get; set; }
        public User User { get; set; } = null!;

        public ICollection<Doctor> Doctors { get; set; } = new List<Doctor>();
    }
}
