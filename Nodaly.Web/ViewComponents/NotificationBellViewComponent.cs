using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Nodaly_Clinic_Appointment_System.Data;
using Nodaly_Clinic_Appointment_System.Helpers;

namespace Nodaly_Clinic_Appointment_System.ViewComponents
{
    // The bell beside the user pill. Red dot = pending actions or unseen updates.
    public class NotificationBellViewComponent : ViewComponent
    {
        private readonly ApplicationDBContext _db;

        public NotificationBellViewComponent(ApplicationDBContext db)
        {
            _db = db;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var role = UserClaimsPrincipal.FindFirstValue(ClaimTypes.Role) ?? "";
            int.TryParse(UserClaimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier), out var userId);
            var onPage = ViewContext.RouteData.Values["action"]?.ToString() == "Notifications";

            var data = await NotificationHelper.BuildAsync(_db, role, userId,
                NotificationHelper.LastSeen(HttpContext.Request, userId));

            ViewBag.Role = role;
            ViewBag.Active = onPage;
            // Updates count as seen while the page is open; pending actions stay until handled
            ViewBag.Dot = data.ActionCount > 0 || (!onPage && data.HasUnseen);
            return View();
        }
    }
}
