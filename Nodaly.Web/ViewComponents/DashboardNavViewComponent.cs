using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Nodaly_Clinic_Appointment_System.Models.ViewModels;

namespace Nodaly_Clinic_Appointment_System.ViewComponents
{
    // Builds the dashboard menu for the signed-in role.
    // To add, remove, rename or re-icon a menu button, edit the Menus table below.
    public class DashboardNavViewComponent : ViewComponent
    {
        private record MenuEntry(string Action, string Label, string Icon);

        private static readonly Dictionary<string, MenuEntry[]> Menus = new()
        {
            ["Admin"] = new[]
            {
                new MenuEntry("Dashboard", "Dashboard", "bi-grid-1x2"),
                new MenuEntry("Clinics", "Clinic Applications", "bi-building"),
                new MenuEntry("Doctors", "Doctors", "bi-person-badge"),
                new MenuEntry("Patients", "Patients", "bi-people"),
                new MenuEntry("Appointments", "Appointments", "bi-calendar-check"),
                new MenuEntry("EmailRequests", "Email Requests", "bi-envelope"),
                new MenuEntry("ActivityLog", "Activity Log", "bi-clock-history"),
            },
            ["Clinic"] = new[]
            {
                new MenuEntry("Dashboard", "Dashboard", "bi-grid-1x2"),
                new MenuEntry("Requests", "Appointment Requests", "bi-inbox"),
                new MenuEntry("ChangeRequests", "Change Requests", "bi-arrow-left-right"),
                new MenuEntry("Book", "Book Walk-in", "bi-calendar-plus"),
                new MenuEntry("Patients", "Patients", "bi-people"),
                new MenuEntry("Doctors", "Doctors & Schedules", "bi-person-badge"),
            },
            ["Doctor"] = new[]
            {
                new MenuEntry("Dashboard", "Dashboard", "bi-grid-1x2"),
                new MenuEntry("Appointments", "My Appointments", "bi-calendar-check"),
                new MenuEntry("Schedule", "My Schedule", "bi-calendar-week"),
            },
            ["Patient"] = new[]
            {
                new MenuEntry("Dashboard", "Dashboard", "bi-grid-1x2"),
                new MenuEntry("RequestAppointment", "Request Appointment", "bi-calendar-plus"),
                new MenuEntry("Appointments", "My Appointments", "bi-calendar-check"),
                new MenuEntry("Records", "My Records", "bi-file-earmark-medical"),
            }
        };

        // part = "rail" (left icons), "top" (pill buttons) or "user" (name chip)
        
        public IViewComponentResult Invoke(string part = "rail", string? activeOverride = null)
        {
            var role = UserClaimsPrincipal.FindFirstValue(ClaimTypes.Role) ?? "";
            var current = activeOverride ?? ViewContext.RouteData.Values["action"]?.ToString() ?? "";
            var name = UserClaimsPrincipal.Identity?.Name ?? "";

            var model = new DashboardNavViewModel
            {
                Role = role,
                UserName = name,
                Email = UserClaimsPrincipal.FindFirstValue(ClaimTypes.Email) ?? "",
                Initials = string.Concat(name.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                                             .Take(2).Select(p => char.ToUpper(p[0])))
            };

            if (Menus.TryGetValue(role, out var entries))
            {
                model.Items = entries
                    .Select(e => new NavItem(e.Action, e.Label, e.Icon, e.Action == current))
                    .ToList();
            }

            var view = part == "top" ? "Top" : part == "user" ? "User" : "Rail";
            return View(view, model);
        }
        
    }
}
