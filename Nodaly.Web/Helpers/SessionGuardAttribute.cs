using Nodaly_Clinic_Appointment_System.Models.Nodaly;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nodaly_Clinic_Appointment_System.Data;

namespace Nodaly_Clinic_Appointment_System.Helpers
{
    // Applied once on AppController, so it covers every controller.
    //  1) Signs the user out after 15 minutes without activity (SRS Security: Sessions).
    //  2) Ends sessions after a password or email change, or when a doctor loses clinic access.
    public class SessionGuardAttribute : ActionFilterAttribute
    {
        public const int IdleMinutes = 15;
        private const string LastActivityKey = "LastActivityUtcTicks";
        private const string Scheme = CookieAuthenticationDefaults.AuthenticationScheme;

        public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var http = context.HttpContext;

            if (http.User.Identity?.IsAuthenticated != true)
            {
                await next();
                return;
            }

            var auth = await http.AuthenticateAsync(Scheme);
            if (auth.Succeeded && auth.Principal != null && auth.Properties != null)
            {
                var now = DateTime.UtcNow;

                if (auth.Properties.Items.TryGetValue(LastActivityKey, out var raw)
                    && long.TryParse(raw, out var ticks)
                    && now - new DateTime(ticks, DateTimeKind.Utc) > TimeSpan.FromMinutes(IdleMinutes))
                {
                    await http.SignOutAsync(Scheme);
                    var tempData = http.RequestServices
                        .GetRequiredService<ITempDataDictionaryFactory>().GetTempData(http);
                    tempData["Error"] = $"You were signed out after {IdleMinutes} minutes of inactivity. Please sign in again.";
                    context.Result = new RedirectToActionResult("SignInView", "Nodaly", null);
                    return;
                }

                // Compare the cookie with the account as it is now
                int.TryParse(auth.Principal.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var userId);
                var account = await http.RequestServices.GetRequiredService<ApplicationDBContext>().Users
                    .AsNoTracking().Where(u => u.Id == userId)
                    .Select(u => new
                    {
                        u.PasswordHash,
                        u.Email,
                        Doctor = u.Doctor == null ? (DoctorApprovalStatus?)null : u.Doctor.ApprovalStatus
                    })
                    .FirstOrDefaultAsync();

                string? reason = null;
                if (account?.Doctor != null && account.Doctor != DoctorApprovalStatus.Approved)
                    reason = AuthHelper.AffiliationDenied;
                else if (account == null
                         || auth.Principal.FindFirst(AuthHelper.PasswordStampClaim)?.Value
                             != AuthHelper.PasswordStamp(account.PasswordHash))
                    reason = "Your session has ended. Please sign in again.";
                else if (auth.Principal.FindFirst(ClaimTypes.Email)?.Value != account.Email)
                    reason = "Your sign-in email was changed. Please sign in with the new one.";

                if (reason != null)
                {
                    await http.SignOutAsync(Scheme);
                    var tempData = http.RequestServices
                        .GetRequiredService<ITempDataDictionaryFactory>().GetTempData(http);
                    tempData["Error"] = reason;
                    context.Result = new RedirectToActionResult("SignInView", "Nodaly", null);
                    return;
                }

                // Still active: record this request as the latest activity
                auth.Properties.Items[LastActivityKey] = now.Ticks.ToString();
                await http.SignInAsync(Scheme, auth.Principal, auth.Properties);
            }

            await next();
        }
    }
}