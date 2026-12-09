using Nodaly_Clinic_Appointment_System.Models.Nodaly;

namespace Nodaly_Clinic_Appointment_System.Helpers
{
    // Small display helpers used by the dashboard views
    public static class UiHelper
    {
        public static string Badge(object status) => status.ToString() switch
        {
            "Pending" => "badge badge-warn",
            "Approved" => "badge badge-ok",
            "Completed" => "badge badge-info",
            "Cancelled" or "Rejected" => "badge badge-off",
            _ => "badge"
        };

        public static string Date(DateOnly d) => d.ToString("MMM d, yyyy");
        public static string Time(TimeOnly t) => t.ToString("h:mm tt");
        public static string Stamp(DateTime utc) => utc.ToLocalTime().ToString("MMM d, yyyy h:mm tt");

        public static int Age(DateTime birthdate)
        {
            var today = DateTime.Today;
            var age = today.Year - birthdate.Year;
            if (birthdate.Date > today.AddYears(-age)) age--;
            return age;
        }

        public static int Count(Dictionary<AppointmentStatus, int> counts, AppointmentStatus status)
            => counts.TryGetValue(status, out var n) ? n : 0;
    }
}
