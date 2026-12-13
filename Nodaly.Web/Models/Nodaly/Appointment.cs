using System.ComponentModel.DataAnnotations;

namespace Nodaly_Clinic_Appointment_System.Models.Nodaly
{
    public enum AppointmentStatus
    {
        Pending,
        Approved,
        Completed,
        Cancelled
    }

    public class Appointment
    {
        public int Id { get; set; }

        public DateOnly AppointmentDate { get; set; }
        public TimeOnly AppointmentTime { get; set; }

        [Required, StringLength(500)]
        public string Reason { get; set; } = string.Empty;

        public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public int PatientId { get; set; }
        public Patient Patient { get; set; } = null!;

        public int DoctorId { get; set; }
        public Doctor Doctor { get; set; } = null!;

        public int? ApprovedByClinicId { get; set; }
        public Clinic? ApprovedByClinic { get; set; }

        public ConsultationRecord? Consultation { get; set; }
    }
}