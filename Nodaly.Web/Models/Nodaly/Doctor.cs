using System.ComponentModel.DataAnnotations;

namespace Nodaly_Clinic_Appointment_System.Models.Nodaly
{
    public enum DoctorApprovalStatus
    {
        Pending,
        Approved,
        Rejected,   // application declined
        Removed     // was accepted, then removed by the clinic
    }

    public class Doctor
    {
        public int Id { get; set; }

        [Required, StringLength(100)]

        [RegularExpression(@"^\p{L}+( \p{L}+)*$", ErrorMessage = "Name can only contain letters and spaces (no numbers or special characters).")]
        public string FullName { get; set; } = string.Empty;

        [Required, StringLength(100)]
        public string Specialization { get; set; } = string.Empty;

        [Required, StringLength(50)]
        public string LicenseNumber { get; set; } = string.Empty;

        [Required]
        [RegularExpression(@"^\d{11}$", ErrorMessage = "Contact number must be exactly 11 digits (numbers only).")]
        public string ContactNumber { get; set; } = string.Empty;

        // The clinic the doctor registered under must accept the doctor (see SQL/dbsetup_proposed_changes.sql)
        public DoctorApprovalStatus ApprovalStatus { get; set; } = DoctorApprovalStatus.Pending;

        public int UserId { get; set; }
        public User User { get; set; } = null!;

        public int ClinicId { get; set; }
        public Clinic Clinic { get; set; } = null!;
        public ICollection<DoctorSchedule> Schedules { get; set; } = new List<DoctorSchedule>();
        public ICollection<DoctorScheduleBlock> ScheduleBlocks { get; set; } = new List<DoctorScheduleBlock>();
        public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    }
}
