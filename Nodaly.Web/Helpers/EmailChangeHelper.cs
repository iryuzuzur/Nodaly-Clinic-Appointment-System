using System.Data;
using Microsoft.EntityFrameworkCore;
using Nodaly_Clinic_Appointment_System.Data;
using Nodaly_Clinic_Appointment_System.Models.Nodaly;

namespace Nodaly_Clinic_Appointment_System.Helpers
{
    // Email change requests for patients, doctors and clinics
    public static class EmailChangeHelper
    {
        private const string Taken = "That email is already registered.";
        private const string Conflict = "Someone else updated this at the same time. Please refresh and try again.";

        public static async Task<(EmailChangeRequest? Request, string? Error)> SubmitAsync(ApplicationDBContext db,
            int userId, string? newEmail, string? confirmEmail)
        {
            var user = await db.Users.Include(u => u.Doctor).Include(u => u.Patient).Include(u => u.Clinic)
                .FirstOrDefaultAsync(u => u.Id == userId);
            if (user == null || user.Role == UserRole.Admin) return (null, "This account cannot request an email change.");

            var email = AuthHelper.NormalizeEmail(newEmail);
            if (email.Length == 0) return (null, "Enter the new email address.");
            if (email != AuthHelper.NormalizeEmail(confirmEmail)) return (null, "The email addresses do not match.");
            if (email == AuthHelper.NormalizeEmail(user.Email)) return (null, "That is already your email address.");

            var request = new EmailChangeRequest
            {
                UserId = user.Id,
                OldEmail = user.Email,
                NewEmail = email,
                CreatedAt = DateTime.UtcNow
            };
            if (user.Role == UserRole.Doctor && user.Doctor != null)
            {
                request.ClinicId = user.Doctor.ClinicId;
                request.ClinicStatus = RequestStatus.Pending;
            }

            var error = AuthHelper.ValidateModel(request);
            if (error != null) return (null, error);
            if (await db.EmailChangeRequests.AnyAsync(r => r.UserId == userId && r.Status == RequestStatus.Pending))
                return (null, "You already have an email change request waiting for review.");
            if (await db.Users.AnyAsync(u => u.Email == email) ||
                await db.EmailChangeRequests.AnyAsync(r => r.NewEmail == email && r.Status == RequestStatus.Pending))
                return (null, Taken);

            db.EmailChangeRequests.Add(request);
            try
            {
                await db.SaveChangesAsync();
            }
            catch (Exception ex) when (ChangeRequestHelper.IsDbConflict(ex))
            {
                return (null, "You already have an email change request waiting for review.");
            }
            return (request, null);
        }

        // First stage, doctor requests only, by the doctor's own clinic
        public static async Task<(EmailChangeRequest? Request, string? Error)> ClinicReviewAsync(ApplicationDBContext db,
            int requestId, int clinicId, int reviewerUserId, bool approve)
        {
            try
            {
                var r = await db.EmailChangeRequests.Include(x => x.User).ThenInclude(u => u.Doctor)
                    .FirstOrDefaultAsync(x => x.Id == requestId && x.ClinicId == clinicId);
                if (r?.User.Doctor == null || r.User.Doctor.ClinicId != clinicId) return (null, "Request not found.");
                if (r.Status != RequestStatus.Pending || r.ClinicStatus != RequestStatus.Pending)
                    return (null, "That request was already reviewed.");
                if (r.User.Doctor.ApprovalStatus != DoctorApprovalStatus.Approved)
                    return (null, "That doctor is not currently affiliated with your clinic.");

                r.ClinicStatus = approve ? RequestStatus.Approved : RequestStatus.Rejected;
                r.ClinicReviewedByUserId = reviewerUserId;
                r.ClinicReviewedAt = DateTime.UtcNow;
                if (!approve) r.Status = RequestStatus.Rejected;

                ChangeRequestHelper.Notify(db, r.UserId, approve
                    ? "Your clinic approved your email change request. It now needs admin approval."
                    : "Your clinic rejected your email change request.", "Profile");
                await db.SaveChangesAsync();   // Status columns are concurrency tokens
                return (r, null);
            }
            catch (Exception ex) when (ChangeRequestHelper.IsDbConflict(ex))
            {
                return (null, Conflict);
            }
        }

        // Final stage. The login email changes only here.
        public static async Task<(EmailChangeRequest? Request, string? Error)> AdminReviewAsync(ApplicationDBContext db,
            int requestId, int adminUserId, bool approve)
        {
            try
            {
                await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
                var r = await db.EmailChangeRequests.Include(x => x.User).ThenInclude(u => u.Doctor)
                    .FirstOrDefaultAsync(x => x.Id == requestId);
                if (r == null) return (null, "Request not found.");
                if (r.Status != RequestStatus.Pending) return (null, "That request was already reviewed.");
                if (r.ClinicStatus != null && r.ClinicStatus != RequestStatus.Approved)
                    return (null, "The doctor's clinic has to approve this first.");

                if (approve)
                {
                    if (r.User.Doctor != null && r.User.Doctor.ApprovalStatus != DoctorApprovalStatus.Approved)
                        return (null, "That doctor is no longer affiliated with a clinic. Reject the request.");
                    if (await db.Users.AnyAsync(u => u.Email == r.NewEmail && u.Id != r.UserId))
                        return (null, Taken + " Reject this request.");
                    r.User.Email = r.NewEmail;   // same user id, so profiles and records are untouched
                }

                r.Status = approve ? RequestStatus.Approved : RequestStatus.Rejected;
                r.AdminReviewedByUserId = adminUserId;
                r.AdminReviewedAt = DateTime.UtcNow;
                ChangeRequestHelper.Notify(db, r.UserId,
                    $"Admin {(approve ? "approved" : "rejected")} your email change request.", "Profile");
                if (approve)
                    ChangeRequestHelper.Notify(db, r.UserId,
                        $"Your email address was changed to {r.NewEmail}.", "Profile");

                await db.SaveChangesAsync();
                await tx.CommitAsync();
                return (r, null);
            }
            catch (Exception ex) when (ChangeRequestHelper.IsDbConflict(ex))
            {
                return (null, Conflict);
            }
        }
    }
}
