using Nodaly_Clinic_Appointment_System.Models.Nodaly;

namespace Nodaly_Clinic_Appointment_System.Helpers
{
    // Builds the JSON shown in the appointment details popup.
    // What is included depends on the role: consultation content is limited to the patient, doctor and clinic,
    // so admins only learn whether a record exists.
    public static class AppointmentDetailsHelper
    {
        public static object Build(Appointment a, string role)
        {
            var seesRecord = role == "Patient" || role == "Doctor" || role == "Clinic";   // read access only
            var p = a.Patient;
            var d = a.Doctor;

            return new
            {
                id = a.Id,
                status = a.Status.ToString(),
                statusClass = UiHelper.Badge(a.Status),
                date = UiHelper.Date(a.AppointmentDate),
                weekday = a.AppointmentDate.DayOfWeek.ToString(),
                time = UiHelper.Time(a.AppointmentTime),
                reason = a.Reason,
                requested = UiHelper.Stamp(a.CreatedAt),
                approvedBy = a.ApprovedByClinic?.ClinicName,

                // the person viewing already knows who they are, so skip their own block
                patient = role == "Patient" || p == null ? null : new
                {
                    id = p.Id,
                    name = p.FullName,
                    age = UiHelper.Age(p.Birthdate),
                    sex = p.Sex,
                    contact = role == "Admin" ? null : p.ContactNumber
                },
                doctor = role == "Doctor" || d == null ? null : new
                {
                    name = d.FullName,
                    specialization = d.Specialization,
                    contact = role == "Admin" ? null : d.ContactNumber,
                    clinic = d.Clinic?.ClinicName,
                    clinicAddress = d.Clinic?.Address
                },

                recordSaved = a.Consultation != null,
                canSeeRecord = seesRecord,
                record = seesRecord && a.Consultation != null
                    ? new
                    {
                        date = UiHelper.Date(a.Consultation.ConsultationDate),
                        diagnosis = a.Consultation.Diagnosis,
                        notes = a.Consultation.TreatmentNotes
                    }
                    : null
            };
        }
    }
}
