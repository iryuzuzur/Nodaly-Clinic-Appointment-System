using Nodaly_Clinic_Appointment_System.Models.Nodaly;

namespace Nodaly_Clinic_Appointment_System.Models.ViewModels
{
    public record NotificationUpdate(string Message, string Details, int AppointmentId, DateTime ActionTime, bool IsNew);

    // Everything on the Notifications page. Each role only fills the lists it needs.
    public class NotificationsViewModel
    {
        public List<Clinic> PendingClinics { get; set; } = new();                       // Admin
        public List<Doctor> PendingDoctors { get; set; } = new();                       // Clinic
        public List<Appointment> PendingRequests { get; set; } = new();                 // Clinic
        public List<Doctor> NoSchedule { get; set; } = new();                           // Clinic
        public List<(Doctor Doctor, int Count)> ScheduleConflicts { get; set; } = new(); // Clinic
        public List<Appointment> OverdueRecords { get; set; } = new();                  // Doctor
        public List<NotificationUpdate> Updates { get; set; } = new();                  // Clinic, Doctor, Patient

        public int ActionCount => PendingClinics.Count + PendingDoctors.Count + PendingRequests.Count
                                  + NoSchedule.Count + ScheduleConflicts.Count + OverdueRecords.Count;

        public bool HasUnseen => Updates.Any(u => u.IsNew);
    }
}
