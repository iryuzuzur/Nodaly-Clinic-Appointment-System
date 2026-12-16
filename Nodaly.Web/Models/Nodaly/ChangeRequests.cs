using System.ComponentModel.DataAnnotations;

namespace Nodaly_Clinic_Appointment_System.Models.Nodaly
{
    // Review state of a request. Kept separate from AppointmentStatus.
    public enum RequestStatus
    {
        Pending,
        Approved,
        Rejected
    }

    public enum AppointmentRequestType
    {
        Reschedule,
        Cancellation
    }

    // A patient's request to move or cancel an appointment. The clinic decides.
    public class AppointmentRequest
    {
        public int Id { get; set; }
        public int AppointmentId { get; set; }
        public Appointment Appointment { get; set; } = null!;
        public AppointmentRequestType Type { get; set; }
        public RequestStatus Status { get; set; } = RequestStatus.Pending;

        [Required, StringLength(500)]
        public string Reason { get; set; } = string.Empty;

        // The slot when the request was made (history), and the proposed slot (reschedule only)
        public DateOnly OriginalDate { get; set; }
        public TimeOnly OriginalTime { get; set; }
        public DateOnly? ProposedDate { get; set; }
        public TimeOnly? ProposedTime { get; set; }

        public int RequestedByUserId { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public int? ReviewedByUserId { get; set; }
        public DateTime? ReviewedAt { get; set; }
        [StringLength(255)]
        public string? ReviewNote { get; set; }
    }

    // A request to change a sign-in email. Doctors need the clinic first, then the admin.
    public class EmailChangeRequest
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public User User { get; set; } = null!;

        [Required, StringLength(150)]
        public string OldEmail { get; set; } = string.Empty;
        [Required, EmailAddress(ErrorMessage = "Enter a valid email address."), StringLength(150)]
        public string NewEmail { get; set; } = string.Empty;

        // Overall result: stays Pending until the last required approval
        public RequestStatus Status { get; set; } = RequestStatus.Pending;

        // Doctor requests only; all three clinic fields are null otherwise
        public int? ClinicId { get; set; }
        public RequestStatus? ClinicStatus { get; set; }
        public int? ClinicReviewedByUserId { get; set; }
        public DateTime? ClinicReviewedAt { get; set; }

        public int? AdminReviewedByUserId { get; set; }
        public DateTime? AdminReviewedAt { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    // In-app message for one user. "New" is decided by the same seen-cookie as the other updates.
    public class Notification
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        [Required, StringLength(255)]
        public string Message { get; set; } = string.Empty;
        // Action on the recipient's own controller to open, and/or the appointment popup to show
        [StringLength(50)]
        public string? Page { get; set; }
        public int? AppointmentId { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
