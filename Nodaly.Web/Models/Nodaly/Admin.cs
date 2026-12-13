using System.ComponentModel.DataAnnotations;

namespace Nodaly_Clinic_Appointment_System.Models.Nodaly
{
    public class Admin
    {
        public int Id { get; set; }

        [Required, StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Phone, StringLength(20)]
        public string? ContactNumber { get; set; }

        public int UserId { get; set; }
        public User User { get; set; } = null!;
    }
}
