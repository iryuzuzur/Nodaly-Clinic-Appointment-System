using System.ComponentModel.DataAnnotations;

namespace Nodaly_Clinic_Appointment_System.Models.Nodaly
{
    public class Patient
    {
        public int Id { get; set; }

        [Required, StringLength(100)]

        [RegularExpression(@"^\p{L}+( \p{L}+)*$", ErrorMessage = "Name can only contain letters and spaces (no numbers or special characters).")]
        public string FullName { get; set; } = string.Empty;

        [DataType(DataType.Date)]
        public DateTime Birthdate { get; set; }

        [Required, StringLength(10)]
        public string Sex { get; set; } = string.Empty;

        [Required]
        [RegularExpression(@"^\d{11}$", ErrorMessage = "Contact number must be exactly 11 digits (numbers only).")]
        public string ContactNumber { get; set; } = string.Empty;

        [Required, StringLength(250)]
        public string Address { get; set; } = string.Empty;

        public int UserId { get; set; }
        public User User { get; set; } = null!;
        public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    }
}
