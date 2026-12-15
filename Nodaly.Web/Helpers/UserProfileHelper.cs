using Nodaly_Clinic_Appointment_System.Models.Nodaly;

namespace Nodaly_Clinic_Appointment_System.Helpers
{
    // Details shown in the admin's profile popup. The recovery code is NOT part of this:
    // it is only released by Admin/RevealRecoveryCode, which writes an activity-log entry each time.
    public static class UserProfileHelper
    {
        public static object Build(User u, bool forAdmin = true)
        {
            var fields = new List<object>();
            void Add(string label, string? value) => fields.Add(new { label, value = string.IsNullOrWhiteSpace(value) ? "—" : value });

            switch (u.Role)
            {
                case UserRole.Patient when u.Patient != null:
                    var p = u.Patient;
                    Add("Full name", p.FullName);
                    Add("Patient ID", "#" + p.Id);
                    Add("Email", u.Email);
                    Add("Contact number", p.ContactNumber);
                    Add("Birth date", p.Birthdate.ToString("MMMM d, yyyy"));
                    Add("Sex", p.Sex);
                    Add("Complete address", p.Address);
                    break;
                case UserRole.Doctor when u.Doctor != null:
                    var d = u.Doctor;
                    Add("Full name", d.FullName);
                    Add("Email", u.Email);
                    Add("Contact number", d.ContactNumber);
                    Add("Specialization", d.Specialization);
                    Add("PRC license number", d.LicenseNumber);
                    Add("Clinic", d.Clinic?.ClinicName);
                    Add("Registration", d.ApprovalStatus.ToString());
                    break;
                case UserRole.Clinic when u.Clinic != null:
                    var c = u.Clinic;
                    Add("Clinic name", c.ClinicName);
                    Add("Clinic address", c.Address);
                    Add("Business permit number", c.BusinessPermitNumber);
                    Add("Owner", c.ContactPerson);
                    Add("Owner contact number", c.ContactNumber);
                    Add("Owner email", u.Email);
                    Add("Application", c.ApplicationStatus.ToString());
                    break;
                case UserRole.Admin when u.Admin != null:
                    var a = u.Admin;
                    Add("Full name", a.FullName);
                    Add("Email", u.Email);
                    Add("Contact number", a.ContactNumber);
                    break;
                default:
                    Add("Email", u.Email);
                    break;
            }

            return new
            {
                userId = u.Id,
                role = u.Role.ToString(),
                title = AuthHelper.GetDisplayName(u),
                fields,
                active = u.IsActive,
                // security details and the recovery code section are for administrators only
                locked = forAdmin && u.LockoutEnd.HasValue && u.LockoutEnd.Value > DateTime.UtcNow,
                mustChangePassword = forAdmin && u.MustChangePassword,
                created = UiHelper.Stamp(u.CreatedAt),
                showRecovery = forAdmin,
                hasRecoveryCode = forAdmin && !string.IsNullOrEmpty(u.RecoveryCode)
            };
        }
    }
}
