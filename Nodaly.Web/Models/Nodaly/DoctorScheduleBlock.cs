using System.ComponentModel.DataAnnotations;

namespace Nodaly_Clinic_Appointment_System.Models.Nodaly
{
    // A period when the doctor cannot take appointments (hospital duty, meeting, leave...).
    // Blocked time is removed from the bookable slots.
    public class DoctorScheduleBlock
    {
        public int Id { get; set; }

        public DateOnly BlockDate { get; set; }
        public TimeOnly StartTime { get; set; }
        public TimeOnly EndTime { get; set; }

        [StringLength(255)]
        public string? Reason { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public int DoctorId { get; set; }
        public Doctor Doctor { get; set; } = null!;
    }
}
