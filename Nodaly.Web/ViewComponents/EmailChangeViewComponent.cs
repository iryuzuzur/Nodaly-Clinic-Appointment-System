using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nodaly_Clinic_Appointment_System.Data;

namespace Nodaly_Clinic_Appointment_System.ViewComponents
{
    // "Request email change" panel with history, shown on the profile pages
    public class EmailChangeViewComponent : ViewComponent
    {
        private readonly ApplicationDBContext _db;

        public EmailChangeViewComponent(ApplicationDBContext db)
        {
            _db = db;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            int.TryParse(UserClaimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier), out var userId);
            ViewBag.Email = await _db.Users.Where(u => u.Id == userId).Select(u => u.Email).FirstOrDefaultAsync();
            ViewBag.Requests = await _db.EmailChangeRequests.Where(r => r.UserId == userId)
                .OrderByDescending(r => r.CreatedAt).Take(20).ToListAsync();
            return View();
        }
    }
}
