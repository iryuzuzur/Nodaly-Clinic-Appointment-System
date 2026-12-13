namespace Nodaly_Clinic_Appointment_System.Models.Nodaly
{
    // One availability window for a doctor. Two kinds, told apart by SpecificDate:
    //   weekly      SpecificDate = null, DayOfWeek set, optionally limited by EffectiveFrom / EffectiveUntil
    //   one-off     SpecificDate set, DayOfWeek = null; replaces the weekly schedule on that date
    public class DoctorSchedule
    {
        public int Id { get; set; }

        public DayOfWeek? DayOfWeek { get; set; }
        public DateOnly? SpecificDate { get; set; }

        public TimeOnly StartTime { get; set; }
        public TimeOnly EndTime { get; set; }

        public int SlotDurationMinutes { get; set; } = 30;

        public DateOnly? EffectiveFrom { get; set; }
        public DateOnly? EffectiveUntil { get; set; }

        // Lets a schedule be switched off without deleting it
        public bool IsActive { get; set; } = true;

        public int DoctorId { get; set; }
        public Doctor Doctor { get; set; } = null!;

        // Read-only helper, not a column
        public bool IsDateSpecific => SpecificDate != null;
    }
}
