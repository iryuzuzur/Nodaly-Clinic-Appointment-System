using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.DependencyInjection;

namespace Nodaly_Clinic_Appointment_System.Helpers
{
    // Applied once on AppController, so it covers every controller.
    //  1) Signs the user out after 15 minutes without activity (SRS Security: Sessions).
    //  2) Keeps a user with a temporary password on the change-password page (SRS ADM-4).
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

                // Still active: record this request as the latest activity
                auth.Properties.Items[LastActivityKey] = now.Ticks.ToString();
                await http.SignInAsync(Scheme, auth.Principal, auth.Properties);
            }

            if (http.User.HasClaim("MustChangePassword", "true"))
            {
                var controller = context.RouteData.Values["controller"] as string;
                var action = context.RouteData.Values["action"] as string;
                var allowed = string.Equals(controller, "Nodaly", StringComparison.OrdinalIgnoreCase)
                              && (string.Equals(action, "ChangePassword", StringComparison.OrdinalIgnoreCase)
                                  || string.Equals(action, "Logout", StringComparison.OrdinalIgnoreCase));
                if (!allowed)
                {
                    context.Result = new RedirectToActionResult("ChangePassword", "Nodaly", null);
                    return;
                }
            }

            await next();
        }
    }
}