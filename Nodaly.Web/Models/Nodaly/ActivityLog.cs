using System.ComponentModel.DataAnnotations;

namespace Nodaly_Clinic_Appointment_System.Models.Nodaly
{
    // Who did what, and when (SRS ADM-6). Never stores diagnosis or treatment text.
    public class ActivityLog
    {
        public int Id { get; set; }

        [Required, StringLength(255)]
        public string Action { get; set; } = string.Empty;

        [StringLength(50)]
        public string? TableName { get; set; }

        public int? RecordId { get; set; }

        public DateTime ActionTime { get; set; } = DateTime.UtcNow;

        public int? UserId { get; set; }
        public User? User { get; set; }
    }
}
