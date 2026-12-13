using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Nodaly_Clinic_Appointment_System.Data;
using Nodaly_Clinic_Appointment_System.Models.Nodaly;
using Nodaly_Clinic_Appointment_System.Helpers;

namespace Nodaly_Clinic_Appointment_System.Controllers
{
    // Shared plumbing for every controller: current user id, activity log, flash messages
    [SessionGuard]
    public abstract class AppController : Controller
    {
        protected readonly ApplicationDBContext _db;

        protected AppController(ApplicationDBContext db)
        {
            _db = db;
        }

        protected int UserId =>
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

        // Saves one ActivityLogs row. Never pass diagnosis / treatment text into 'action'.
        protected async Task LogAsync(string action, string? table = null, int? recordId = null, int? userId = null)
        {
            var uid = userId ?? (UserId == 0 ? (int?)null : UserId);
            _db.ActivityLogs.Add(new ActivityLog
            {
                UserId = uid,
                Action = action.Length > 255 ? action[..255] : action,
                TableName = table,
                RecordId = recordId,
                ActionTime = DateTime.UtcNow
            });
            await _db.SaveChangesAsync();
        }

        // Buttons on the Notifications page post returnTo so the user stays there
        protected string BackTo(string fallback) =>
            Request.Form["returnTo"] == "Notifications" ? "Notifications" : fallback;

        protected IActionResult Done(string message, string action, object? routeValues = null)
        {
            TempData["Success"] = message;
            return RedirectToAction(action, routeValues);
        }

        protected IActionResult Fail(string message, string action, object? routeValues = null)
        {
            TempData["Error"] = message;
            return RedirectToAction(action, routeValues);
        }
    }
}
