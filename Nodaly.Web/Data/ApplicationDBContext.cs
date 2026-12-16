using Microsoft.EntityFrameworkCore;
using Nodaly_Clinic_Appointment_System.Models.Nodaly;

namespace Nodaly_Clinic_Appointment_System.Data
{
    public class ApplicationDBContext : DbContext
    {
        public ApplicationDBContext(DbContextOptions<ApplicationDBContext> options)
            : base(options)
        {
        }

        public DbSet<User> Users { get; set; }
        public DbSet<Admin> Admins { get; set; }
        public DbSet<Clinic> Clinics { get; set; }
        public DbSet<Doctor> Doctors { get; set; }
        public DbSet<Patient> Patients { get; set; }
        public DbSet<DoctorSchedule> DoctorSchedules { get; set; }
        public DbSet<DoctorScheduleBlock> DoctorScheduleBlocks { get; set; }
        public DbSet<Appointment> Appointments { get; set; }
        public DbSet<ConsultationRecord> ConsultationRecords { get; set; }
        public DbSet<ActivityLog> ActivityLogs { get; set; }
        public DbSet<AppointmentRequest> AppointmentRequests { get; set; }
        public DbSet<EmailChangeRequest> EmailChangeRequests { get; set; }
        public DbSet<Notification> Notifications { get; set; }
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // users
            modelBuilder.Entity<User>(e =>
            {
                e.HasIndex(u => u.Email).IsUnique();
                e.Property(u => u.Role).HasConversion<string>().HasMaxLength(20);
            });

            // Status columns are concurrency tokens, so two reviewers cannot both decide a request
            modelBuilder.Entity<AppointmentRequest>(e =>
            {
                e.Property(r => r.Type).HasConversion<string>().HasMaxLength(20);
                e.Property(r => r.Status).HasConversion<string>().HasMaxLength(20).IsConcurrencyToken();
                e.HasOne(r => r.Appointment)
                 .WithMany()
                 .HasForeignKey(r => r.AppointmentId)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<EmailChangeRequest>(e =>
            {
                e.Property(r => r.Status).HasConversion<string>().HasMaxLength(20).IsConcurrencyToken();
                e.Property(r => r.ClinicStatus).HasConversion<string>().HasMaxLength(20).IsConcurrencyToken();
                e.HasOne(r => r.User)
                 .WithMany()
                 .HasForeignKey(r => r.UserId)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            // Each profile table has exactly one user (1:1), and a user has at most one profile
            modelBuilder.Entity<Admin>(e =>
            {
                e.HasIndex(a => a.UserId).IsUnique();
                e.HasOne(a => a.User)
                 .WithOne(u => u.Admin)
                 .HasForeignKey<Admin>(a => a.UserId)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<Clinic>(e =>
            {
                e.HasIndex(c => c.UserId).IsUnique();
                e.HasIndex(c => c.BusinessPermitNumber).IsUnique();
                e.Property(c => c.ApplicationStatus).HasConversion<string>().HasMaxLength(20);
                e.HasOne(c => c.User)
                 .WithOne(u => u.Clinic)
                 .HasForeignKey<Clinic>(c => c.UserId)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<Doctor>(e =>
            {
                e.HasIndex(d => d.UserId).IsUnique();
                e.HasIndex(d => d.LicenseNumber).IsUnique();
                e.Property(d => d.ApprovalStatus).HasConversion<string>().HasMaxLength(20);
                e.HasOne(d => d.User)
                 .WithOne(u => u.Doctor)
                 .HasForeignKey<Doctor>(d => d.UserId)
                 .OnDelete(DeleteBehavior.Restrict);
                e.HasOne(d => d.Clinic)
                 .WithMany(c => c.Doctors)
                 .HasForeignKey(d => d.ClinicId)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<Patient>(e =>
            {
                e.HasIndex(p => p.UserId).IsUnique();
                e.HasOne(p => p.User)
                 .WithOne(u => u.Patient)
                 .HasForeignKey<Patient>(p => p.UserId)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<DoctorSchedule>(e =>
            {
                e.Property(s => s.DayOfWeek).HasConversion<string>().HasMaxLength(10);
                e.HasOne(s => s.Doctor)
                 .WithMany(d => d.Schedules)
                 .HasForeignKey(s => s.DoctorId)
                 .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<DoctorScheduleBlock>(e =>
            {
                e.HasIndex(b => new { b.DoctorId, b.BlockDate });
                e.HasOne(b => b.Doctor)
                 .WithMany(d => d.ScheduleBlocks)
                 .HasForeignKey(b => b.DoctorId)
                 .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Appointment>(e =>
            {
                e.Property(a => a.Status).HasConversion<string>().HasMaxLength(20);
                e.HasIndex(a => new { a.DoctorId, a.AppointmentDate, a.AppointmentTime });

                e.HasOne(a => a.Patient)
                 .WithMany(p => p.Appointments)
                 .HasForeignKey(a => a.PatientId)
                 .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(a => a.Doctor)
                 .WithMany(d => d.Appointments)
                 .HasForeignKey(a => a.DoctorId)
                 .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(a => a.ApprovedByClinic)
                 .WithMany()
                 .HasForeignKey(a => a.ApprovedByClinicId)
                 .OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<ConsultationRecord>(e =>
            {
                e.HasIndex(c => c.AppointmentId).IsUnique();
                e.HasOne(c => c.Appointment)
                 .WithOne(a => a.Consultation)
                 .HasForeignKey<ConsultationRecord>(c => c.AppointmentId)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<ActivityLog>(e =>
            {
                e.HasIndex(l => l.ActionTime);
                e.HasOne(l => l.User)
                 .WithMany()
                 .HasForeignKey(l => l.UserId)
                 .OnDelete(DeleteBehavior.SetNull);
            });
        }
    }
}