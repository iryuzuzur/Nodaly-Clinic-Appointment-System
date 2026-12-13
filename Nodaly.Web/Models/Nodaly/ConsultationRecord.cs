using System.ComponentModel.DataAnnotations;

namespace Nodaly_Clinic_Appointment_System.Models.Nodaly
{
    public class ConsultationRecord
    {
        public int Id { get; set; }

        public DateOnly ConsultationDate { get; set; }

        [Required]
        public string Diagnosis { get; set; } = string.Empty;

        [Required]
        public string TreatmentNotes { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public int AppointmentId { get; set; }
        public Appointment Appointment { get; set; } = null!;
    }
}