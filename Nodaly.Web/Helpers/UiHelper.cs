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
            "Cancelled" or "Rejected" or "Removed" => "badge badge-off",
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

        // Weekly schedules first (Monday..Sunday), one-off dates after them
        public static int DayOrder(DayOfWeek? d) => d == null ? 8 : d == DayOfWeek.Sunday ? 7 : (int)d.Value;

        public static string Effective(DateOnly? start, DateOnly? end)
        {
            if (start == null && end == null) return "Always";
            if (end == null) return $"From {Date(start!.Value)}";
            if (start == null) return $"Until {Date(end.Value)}";
            return $"{Date(start.Value)} – {Date(end.Value)}";
        }

        public static string Range(TimeOnly start, TimeOnly end) => $"{Time(start)} – {Time(end)}";

        public static int Count(Dictionary<AppointmentStatus, int> counts, AppointmentStatus status)
            => counts.TryGetValue(status, out var n) ? n : 0;
    }
}
