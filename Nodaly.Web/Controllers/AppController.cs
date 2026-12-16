using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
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

        // Forms in the floating notifications panel post the page the user was on, so they land back there
        private string? ReturnUrl
        {
            get
            {
                var url = Request.HasFormContentType ? Request.Form["returnUrl"].ToString() : "";
                return !string.IsNullOrEmpty(url) && Url.IsLocalUrl(url) ? url : null;
            }
        }

        protected IActionResult Done(string message, string action, object? routeValues = null)
        {
            TempData["Success"] = message;
            return ReturnUrl is { } back ? LocalRedirect(back) : RedirectToAction(action, routeValues);
        }

        protected IActionResult Fail(string message, string action, object? routeValues = null)
        {
            TempData["Error"] = message;
            return ReturnUrl is { } back ? LocalRedirect(back) : RedirectToAction(action, routeValues);
        }

        // Posted from the email change panel on the Patient, Doctor and Clinic profile pages
        [Authorize(Roles = "Patient,Doctor,Clinic"), HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> RequestEmailChange(string? newEmail, string? confirmEmail)
        {
            var (r, error) = await EmailChangeHelper.SubmitAsync(_db, UserId, newEmail, confirmEmail);
            if (error != null) return Fail(error, "Profile");

            await LogAsync($"Submitted email change request #{r!.Id}", "EmailChangeRequests", r.Id);
            return Done("Email change request sent. Your email stays the same until it is approved.", "Profile");
        }

        // Content of the floating notifications panel (the same lists as the Notifications page)
        [HttpGet]
        public async Task<IActionResult> NotificationsPanel()
        {
            var role = User.FindFirstValue(ClaimTypes.Role) ?? "";
            var model = await NotificationHelper.BuildAsync(_db, role, UserId, NotificationHelper.LastSeen(Request, UserId));
            NotificationHelper.MarkSeen(Response, UserId);
            Response.Headers.CacheControl = "no-store";
            return PartialView("_NotificationsContent", model);
        }
    }
}
