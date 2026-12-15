USE clinic_db;
SELECT u.Email,u.IsActive,d.FullName,d.ApprovalStatus,c.ClinicName,s.DayOfWeek,s.StartTime,s.EndTime,s.SlotDurationMinutes,s.IsActive AS ScheduleActive FROM Users u JOIN Doctors d ON d.UserId=u.Id JOIN Clinics c ON c.Id=d.ClinicId LEFT JOIN DoctorSchedules s ON s.DoctorId=d.Id WHERE u.Email='qa.common.doctor@qa-nodaly.test';
SELECT COUNT(*) AS QaUsers FROM Users WHERE Email LIKE '%@qa-nodaly.test' OR Email LIKE '%@qa-f06.test';
