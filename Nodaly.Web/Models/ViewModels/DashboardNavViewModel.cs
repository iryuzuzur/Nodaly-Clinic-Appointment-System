namespace Nodaly_Clinic_Appointment_System.Models.ViewModels
{
    // One button in the dashboard menu (used by the left icon rail and the top bar).
    public record NavItem(string Action, string Label, string Icon, bool IsActive);

    // Everything the dashboard menu needs to draw itself. Frontend only: no database access.
    public class DashboardNavViewModel
    {
        public string Role { get; set; } = "";
        public string UserName { get; set; } = "";
        public string Email { get; set; } = "";
        public string Initials { get; set; } = "";
        public List<NavItem> Items { get; set; } = new();
    }
}
