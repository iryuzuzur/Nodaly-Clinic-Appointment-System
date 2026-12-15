-- Run ONCE on an isolated test database AFTER the demo INSERT section of db-finaldata.md.
-- Do not run the TRUNCATE section of db-finaldata.md after this script.
-- All fixture identities are intentionally separate from demo doctors and patients.
-- Recreate the isolated test database for each full run; do not run against production.
USE clinic_db;
START TRANSACTION;
SET @t = CURDATE();
SET @ca = (SELECT c.Id FROM Clinics c JOIN Users u ON c.UserId=u.Id WHERE u.Email='clinic1@demo.nodaly.ph');
SET @admin = (SELECT Id FROM Users WHERE Email='admin1@demo.nodaly.ph' AND Role='Admin' AND IsActive=1);
SET @pw = (SELECT PasswordHash FROM Users WHERE Id=@admin);
-- Missing or unapproved demo clinic / inactive admin causes the first INSERT to fail (NOT NULL hash).
SET @ca = (SELECT c.Id FROM Clinics c JOIN Users u ON c.UserId=u.Id
           WHERE u.Email='clinic1@demo.nodaly.ph' AND u.Role='Clinic' AND u.IsActive=1 AND c.ApplicationStatus='Approved');
SET @pw = IF(@ca IS NULL, NULL, @pw);
INSERT INTO Users (Email,PasswordHash,Role,IsActive,FailedLoginAttempts,LockoutEnd,MustChangePassword,RecoveryCode) VALUES ('qa.f06.clinicb@qa-nodaly.test',@pw,'Clinic',1,0,NULL,0,REPLACE(UUID(),'-',''));
SET @cbu = LAST_INSERT_ID();
INSERT INTO Clinics (ClinicName,ContactPerson,ContactNumber,Address,BusinessPermitNumber,ApplicationStatus,DateReviewed,UserId) VALUES ('QA F06 Clinic B','QA Contact','09170000000','Fictional QA address','QA-NODALY-CB','Approved',NOW(),@cbu);
SET @cb=LAST_INSERT_ID();
INSERT INTO Users (Email,PasswordHash,Role,IsActive,FailedLoginAttempts,LockoutEnd,MustChangePassword,RecoveryCode) VALUES ('qa.common.doctor@qa-nodaly.test',@pw,'Doctor',1,0,NULL,0,REPLACE(UUID(),'-',''));
SET @commonu = LAST_INSERT_ID();
INSERT INTO Doctors (FullName,Specialization,LicenseNumber,ContactNumber,UserId,ClinicId,ApprovalStatus) VALUES ('QA Common Doctor','Family Medicine','QA-NODALY-common','09170000000',@commonu,@ca,'Approved');
SET @common = LAST_INSERT_ID();
INSERT INTO DoctorSchedules (DoctorId,DayOfWeek,SpecificDate,StartTime,EndTime,SlotDurationMinutes,EffectiveFrom,EffectiveUntil,IsActive) VALUES (@common,'Monday',NULL,'09:00:00','12:00:00',30,NULL,NULL,1);
INSERT INTO Users (Email,PasswordHash,Role,IsActive,FailedLoginAttempts,LockoutEnd,MustChangePassword,RecoveryCode) VALUES ('qa.tc19.patient@qa-nodaly.test',@pw,'Patient',1,0,NULL,0,REPLACE(UUID(),'-',''));
SET @p19u = LAST_INSERT_ID();
INSERT INTO Patients (FullName,Birthdate,Sex,ContactNumber,Address,UserId) VALUES ('QA TC19 Patient','1990-01-15','Female','09170000001','Fictional QA address',@p19u);
SET @p19 = LAST_INSERT_ID();
INSERT INTO Appointments (PatientId,DoctorId,AppointmentDate,AppointmentTime,Reason,Status,ApprovedByClinicId) VALUES (@p19,@common,DATE_ADD(@t, INTERVAL -1 DAY),'09:00:00','QA completion rule','Approved',@ca);
SET @a19 = LAST_INSERT_ID();
INSERT INTO Users (Email,PasswordHash,Role,IsActive,FailedLoginAttempts,LockoutEnd,MustChangePassword,RecoveryCode) VALUES ('qa.d26a@qa-nodaly.test',@pw,'Doctor',1,0,NULL,0,REPLACE(UUID(),'-',''));
SET @d26au = LAST_INSERT_ID();
INSERT INTO Doctors (FullName,Specialization,LicenseNumber,ContactNumber,UserId,ClinicId,ApprovalStatus) VALUES ('QA F06 Doctor 26A','Family Medicine','QA-NODALY-d26a','09170000000',@d26au,@ca,'Approved');
SET @d26a = LAST_INSERT_ID();
INSERT INTO Users (Email,PasswordHash,Role,IsActive,FailedLoginAttempts,LockoutEnd,MustChangePassword,RecoveryCode) VALUES ('qa.d26c@qa-nodaly.test',@pw,'Doctor',1,0,NULL,0,REPLACE(UUID(),'-',''));
SET @d26cu = LAST_INSERT_ID();
INSERT INTO Doctors (FullName,Specialization,LicenseNumber,ContactNumber,UserId,ClinicId,ApprovalStatus) VALUES ('QA F06 Doctor 26C','Family Medicine','QA-NODALY-d26c','09170000000',@d26cu,@cb,'Approved');
SET @d26c = LAST_INSERT_ID();
INSERT INTO Users (Email,PasswordHash,Role,IsActive,FailedLoginAttempts,LockoutEnd,MustChangePassword,RecoveryCode) VALUES ('qa.p26a@qa-nodaly.test',@pw,'Patient',1,0,NULL,0,REPLACE(UUID(),'-',''));
SET @p26au = LAST_INSERT_ID();
INSERT INTO Patients (FullName,Birthdate,Sex,ContactNumber,Address,UserId) VALUES ('QA F06 Patient 26A','1990-01-15','Female','09170000001','Fictional QA address',@p26au);
SET @p26a = LAST_INSERT_ID();
INSERT INTO Appointments (PatientId,DoctorId,AppointmentDate,AppointmentTime,Reason,Status,ApprovedByClinicId) VALUES (@p26a,@d26a,DATE_ADD(@t, INTERVAL 2 DAY),'09:00:00','TC26-A-PENDING','Pending',NULL);
SET @a26a0 = LAST_INSERT_ID();
INSERT INTO Appointments (PatientId,DoctorId,AppointmentDate,AppointmentTime,Reason,Status,ApprovedByClinicId) VALUES (@p26a,@d26a,DATE_ADD(@t, INTERVAL 2 DAY),'10:00:00','TC26-A-APPROVED','Approved',@ca);
SET @a26a1 = LAST_INSERT_ID();
INSERT INTO Appointments (PatientId,DoctorId,AppointmentDate,AppointmentTime,Reason,Status,ApprovedByClinicId) VALUES (@p26a,@d26a,DATE_ADD(@t, INTERVAL -2 DAY),'11:00:00','TC26-A-COMPLETED','Completed',@ca);
SET @a26a2 = LAST_INSERT_ID();
INSERT INTO ConsultationRecords (AppointmentId,ConsultationDate,Diagnosis,TreatmentNotes) VALUES (@a26a2,DATE_ADD(@t, INTERVAL -2 DAY),'QA diagnosis','QA notes');
INSERT INTO Appointments (PatientId,DoctorId,AppointmentDate,AppointmentTime,Reason,Status,ApprovedByClinicId) VALUES (@p26a,@d26a,DATE_ADD(@t, INTERVAL -2 DAY),'12:00:00','TC26-A-CANCELLED','Cancelled',NULL);
SET @a26a3 = LAST_INSERT_ID();
INSERT INTO Users (Email,PasswordHash,Role,IsActive,FailedLoginAttempts,LockoutEnd,MustChangePassword,RecoveryCode) VALUES ('qa.p26b@qa-nodaly.test',@pw,'Patient',1,0,NULL,0,REPLACE(UUID(),'-',''));
SET @p26bu = LAST_INSERT_ID();
INSERT INTO Patients (FullName,Birthdate,Sex,ContactNumber,Address,UserId) VALUES ('QA F06 Patient 26B','1990-01-15','Female','09170000001','Fictional QA address',@p26bu);
SET @p26b = LAST_INSERT_ID();
INSERT INTO Appointments (PatientId,DoctorId,AppointmentDate,AppointmentTime,Reason,Status,ApprovedByClinicId) VALUES (@p26b,@d26c,DATE_ADD(@t, INTERVAL 2 DAY),'09:00:00','TC26-B-PENDING','Pending',NULL);
SET @a26b0 = LAST_INSERT_ID();
INSERT INTO Appointments (PatientId,DoctorId,AppointmentDate,AppointmentTime,Reason,Status,ApprovedByClinicId) VALUES (@p26b,@d26c,DATE_ADD(@t, INTERVAL 2 DAY),'10:00:00','TC26-B-APPROVED','Approved',@cb);
SET @a26b1 = LAST_INSERT_ID();
INSERT INTO Appointments (PatientId,DoctorId,AppointmentDate,AppointmentTime,Reason,Status,ApprovedByClinicId) VALUES (@p26b,@d26c,DATE_ADD(@t, INTERVAL -2 DAY),'11:00:00','TC26-B-COMPLETED','Completed',@cb);
SET @a26b2 = LAST_INSERT_ID();
INSERT INTO ConsultationRecords (AppointmentId,ConsultationDate,Diagnosis,TreatmentNotes) VALUES (@a26b2,DATE_ADD(@t, INTERVAL -2 DAY),'QA diagnosis','QA notes');
INSERT INTO Appointments (PatientId,DoctorId,AppointmentDate,AppointmentTime,Reason,Status,ApprovedByClinicId) VALUES (@p26b,@d26c,DATE_ADD(@t, INTERVAL -2 DAY),'12:00:00','TC26-B-CANCELLED','Cancelled',NULL);
SET @a26b3 = LAST_INSERT_ID();
INSERT INTO Users (Email,PasswordHash,Role,IsActive,FailedLoginAttempts,LockoutEnd,MustChangePassword,RecoveryCode) VALUES ('qa.d27a@qa-nodaly.test',@pw,'Doctor',1,0,NULL,0,REPLACE(UUID(),'-',''));
SET @d27au = LAST_INSERT_ID();
INSERT INTO Doctors (FullName,Specialization,LicenseNumber,ContactNumber,UserId,ClinicId,ApprovalStatus) VALUES ('QA F06 Doctor 27A','Family Medicine','QA-NODALY-d27a','09170000000',@d27au,@ca,'Approved');
SET @d27a = LAST_INSERT_ID();
INSERT INTO Users (Email,PasswordHash,Role,IsActive,FailedLoginAttempts,LockoutEnd,MustChangePassword,RecoveryCode) VALUES ('qa.d27b@qa-nodaly.test',@pw,'Doctor',1,0,NULL,0,REPLACE(UUID(),'-',''));
SET @d27bu = LAST_INSERT_ID();
INSERT INTO Doctors (FullName,Specialization,LicenseNumber,ContactNumber,UserId,ClinicId,ApprovalStatus) VALUES ('QA Match','Family Medicine','QA-NODALY-d27b','09170000000',@d27bu,@ca,'Approved');
SET @d27b = LAST_INSERT_ID();
INSERT INTO Users (Email,PasswordHash,Role,IsActive,FailedLoginAttempts,LockoutEnd,MustChangePassword,RecoveryCode) VALUES ('qa.d27c@qa-nodaly.test',@pw,'Doctor',1,0,NULL,0,REPLACE(UUID(),'-',''));
SET @d27cu = LAST_INSERT_ID();
INSERT INTO Doctors (FullName,Specialization,LicenseNumber,ContactNumber,UserId,ClinicId,ApprovalStatus) VALUES ('QA F06 Doctor 27C','Family Medicine','QA-NODALY-d27c','09170000000',@d27cu,@cb,'Approved');
SET @d27c = LAST_INSERT_ID();
INSERT INTO Users (Email,PasswordHash,Role,IsActive,FailedLoginAttempts,LockoutEnd,MustChangePassword,RecoveryCode) VALUES ('qa.p27m@qa-nodaly.test',@pw,'Patient',1,0,NULL,0,REPLACE(UUID(),'-',''));
SET @p27mu = LAST_INSERT_ID();
INSERT INTO Patients (FullName,Birthdate,Sex,ContactNumber,Address,UserId) VALUES ('QA Match','1990-01-15','Female','09170000001','Fictional QA address',@p27mu);
SET @p27m = LAST_INSERT_ID();
INSERT INTO Users (Email,PasswordHash,Role,IsActive,FailedLoginAttempts,LockoutEnd,MustChangePassword,RecoveryCode) VALUES ('qa.p27o@qa-nodaly.test',@pw,'Patient',1,0,NULL,0,REPLACE(UUID(),'-',''));
SET @p27ou = LAST_INSERT_ID();
INSERT INTO Patients (FullName,Birthdate,Sex,ContactNumber,Address,UserId) VALUES ('QA Other','1990-01-15','Female','09170000001','Fictional QA address',@p27ou);
SET @p27o = LAST_INSERT_ID();
INSERT INTO Appointments (PatientId,DoctorId,AppointmentDate,AppointmentTime,Reason,Status,ApprovedByClinicId) VALUES (@p27m,@d27a,DATE_ADD(@t, INTERVAL 3 DAY),'09:00:00','TC27-X','Pending',NULL);
SET @a27x = LAST_INSERT_ID();
INSERT INTO Appointments (PatientId,DoctorId,AppointmentDate,AppointmentTime,Reason,Status,ApprovedByClinicId) VALUES (@p27o,@d27b,DATE_ADD(@t, INTERVAL 3 DAY),'09:00:00','TC27-Y','Pending',NULL);
SET @a27y = LAST_INSERT_ID();
INSERT INTO Appointments (PatientId,DoctorId,AppointmentDate,AppointmentTime,Reason,Status,ApprovedByClinicId) VALUES (@p27m,@d27a,DATE_ADD(@t, INTERVAL 3 DAY),'10:00:00','TC27-Z','Approved',@ca);
SET @a27z = LAST_INSERT_ID();
INSERT INTO Appointments (PatientId,DoctorId,AppointmentDate,AppointmentTime,Reason,Status,ApprovedByClinicId) VALUES (@p27m,@d27c,DATE_ADD(@t, INTERVAL 3 DAY),'09:00:00','TC27-W','Pending',NULL);
SET @a27w = LAST_INSERT_ID();
INSERT INTO Users (Email,PasswordHash,Role,IsActive,FailedLoginAttempts,LockoutEnd,MustChangePassword,RecoveryCode) VALUES ('f06.doc28a@qa-f06.test',@pw,'Doctor',1,0,NULL,0,REPLACE(UUID(),'-',''));
SET @d28au = LAST_INSERT_ID();
INSERT INTO Doctors (FullName,Specialization,LicenseNumber,ContactNumber,UserId,ClinicId,ApprovalStatus) VALUES ('QA F06 Doctor 28A','Family Medicine','QA-NODALY-d28a','09170000000',@d28au,@ca,'Approved');
SET @d28a = LAST_INSERT_ID();
INSERT INTO Users (Email,PasswordHash,Role,IsActive,FailedLoginAttempts,LockoutEnd,MustChangePassword,RecoveryCode) VALUES ('qa.d28b@qa-nodaly.test',@pw,'Doctor',1,0,NULL,0,REPLACE(UUID(),'-',''));
SET @d28bu = LAST_INSERT_ID();
INSERT INTO Doctors (FullName,Specialization,LicenseNumber,ContactNumber,UserId,ClinicId,ApprovalStatus) VALUES ('QA F06 Doctor 28B','Family Medicine','QA-NODALY-d28b','09170000000',@d28bu,@ca,'Approved');
SET @d28b = LAST_INSERT_ID();
INSERT INTO Users (Email,PasswordHash,Role,IsActive,FailedLoginAttempts,LockoutEnd,MustChangePassword,RecoveryCode) VALUES ('qa.p28@qa-nodaly.test',@pw,'Patient',1,0,NULL,0,REPLACE(UUID(),'-',''));
SET @p28u = LAST_INSERT_ID();
INSERT INTO Patients (FullName,Birthdate,Sex,ContactNumber,Address,UserId) VALUES ('QA F06 Patient 28','1990-01-15','Female','09170000001','Fictional QA address',@p28u);
SET @p28 = LAST_INSERT_ID();
INSERT INTO Appointments (PatientId,DoctorId,AppointmentDate,AppointmentTime,Reason,Status,ApprovedByClinicId) VALUES (@p28,@d28a,DATE_ADD(@t, INTERVAL 2 DAY),'09:00:00','QA-X','Approved',@ca);
SET @a28x = LAST_INSERT_ID();
INSERT INTO Appointments (PatientId,DoctorId,AppointmentDate,AppointmentTime,Reason,Status,ApprovedByClinicId) VALUES (@p28,@d28a,DATE_ADD(@t, INTERVAL -2 DAY),'09:00:00','QA-Y','Completed',@ca);
SET @a28y = LAST_INSERT_ID();
INSERT INTO ConsultationRecords (AppointmentId,ConsultationDate,Diagnosis,TreatmentNotes) VALUES (@a28y,DATE_ADD(@t, INTERVAL -2 DAY),'QA diagnosis','QA notes');
INSERT INTO Appointments (PatientId,DoctorId,AppointmentDate,AppointmentTime,Reason,Status,ApprovedByClinicId) VALUES (@p28,@d28b,DATE_ADD(@t, INTERVAL 2 DAY),'09:00:00','QA-Z','Approved',@ca);
SET @a28z = LAST_INSERT_ID();
INSERT INTO Appointments (PatientId,DoctorId,AppointmentDate,AppointmentTime,Reason,Status,ApprovedByClinicId) VALUES (@p28,@d28b,DATE_ADD(@t, INTERVAL -2 DAY),'09:00:00','QA-W','Completed',@ca);
SET @a28w = LAST_INSERT_ID();
INSERT INTO ConsultationRecords (AppointmentId,ConsultationDate,Diagnosis,TreatmentNotes) VALUES (@a28w,DATE_ADD(@t, INTERVAL -2 DAY),'QA diagnosis','QA notes');
INSERT INTO Users (Email,PasswordHash,Role,IsActive,FailedLoginAttempts,LockoutEnd,MustChangePassword,RecoveryCode) VALUES ('f06.doc29a@qa-f06.test',@pw,'Doctor',1,0,NULL,0,REPLACE(UUID(),'-',''));
SET @d29au = LAST_INSERT_ID();
INSERT INTO Doctors (FullName,Specialization,LicenseNumber,ContactNumber,UserId,ClinicId,ApprovalStatus) VALUES ('QA F06 Doctor 29A','Family Medicine','QA-NODALY-d29a','09170000000',@d29au,@ca,'Approved');
SET @d29a = LAST_INSERT_ID();
INSERT INTO Users (Email,PasswordHash,Role,IsActive,FailedLoginAttempts,LockoutEnd,MustChangePassword,RecoveryCode) VALUES ('qa.d29b@qa-nodaly.test',@pw,'Doctor',1,0,NULL,0,REPLACE(UUID(),'-',''));
SET @d29bu = LAST_INSERT_ID();
INSERT INTO Doctors (FullName,Specialization,LicenseNumber,ContactNumber,UserId,ClinicId,ApprovalStatus) VALUES ('QA F06 Doctor 29B','Family Medicine','QA-NODALY-d29b','09170000000',@d29bu,@ca,'Approved');
SET @d29b = LAST_INSERT_ID();
INSERT INTO DoctorSchedules (DoctorId,DayOfWeek,SpecificDate,StartTime,EndTime,SlotDurationMinutes,EffectiveFrom,EffectiveUntil,IsActive) VALUES (@d29a,NULL,@t,'09:00:00','12:00:00',30,NULL,NULL,1);
INSERT INTO DoctorSchedules (DoctorId,DayOfWeek,SpecificDate,StartTime,EndTime,SlotDurationMinutes,EffectiveFrom,EffectiveUntil,IsActive) VALUES (@d29a,NULL,DATE_ADD(@t, INTERVAL 1 DAY),'09:00:00','12:00:00',30,NULL,NULL,1);
INSERT INTO Users (Email,PasswordHash,Role,IsActive,FailedLoginAttempts,LockoutEnd,MustChangePassword,RecoveryCode) VALUES ('qa.p29a@qa-nodaly.test',@pw,'Patient',1,0,NULL,0,REPLACE(UUID(),'-',''));
SET @p29au = LAST_INSERT_ID();
INSERT INTO Patients (FullName,Birthdate,Sex,ContactNumber,Address,UserId) VALUES ('QA F06 Patient 29A','1990-01-15','Female','09170000001','Fictional QA address',@p29au);
SET @p29a = LAST_INSERT_ID();
INSERT INTO Appointments (PatientId,DoctorId,AppointmentDate,AppointmentTime,Reason,Status,ApprovedByClinicId) VALUES (@p29a,@d29a,@t,'09:00:00','QA-29-A','Pending',NULL);
SET @a29a = LAST_INSERT_ID();
INSERT INTO Users (Email,PasswordHash,Role,IsActive,FailedLoginAttempts,LockoutEnd,MustChangePassword,RecoveryCode) VALUES ('qa.p29b@qa-nodaly.test',@pw,'Patient',1,0,NULL,0,REPLACE(UUID(),'-',''));
SET @p29bu = LAST_INSERT_ID();
INSERT INTO Patients (FullName,Birthdate,Sex,ContactNumber,Address,UserId) VALUES ('QA F06 Patient 29B','1990-01-15','Female','09170000001','Fictional QA address',@p29bu);
SET @p29b = LAST_INSERT_ID();
INSERT INTO Appointments (PatientId,DoctorId,AppointmentDate,AppointmentTime,Reason,Status,ApprovedByClinicId) VALUES (@p29b,@d29a,@t,'10:00:00','QA-29-B','Approved',@ca);
SET @a29b = LAST_INSERT_ID();
INSERT INTO Users (Email,PasswordHash,Role,IsActive,FailedLoginAttempts,LockoutEnd,MustChangePassword,RecoveryCode) VALUES ('qa.p29c@qa-nodaly.test',@pw,'Patient',1,0,NULL,0,REPLACE(UUID(),'-',''));
SET @p29cu = LAST_INSERT_ID();
INSERT INTO Patients (FullName,Birthdate,Sex,ContactNumber,Address,UserId) VALUES ('QA F06 Patient 29C','1990-01-15','Female','09170000001','Fictional QA address',@p29cu);
SET @p29c = LAST_INSERT_ID();
INSERT INTO Appointments (PatientId,DoctorId,AppointmentDate,AppointmentTime,Reason,Status,ApprovedByClinicId) VALUES (@p29c,@d29a,DATE_ADD(@t, INTERVAL 1 DAY),'09:00:00','QA-29-C','Approved',@ca);
SET @a29c = LAST_INSERT_ID();
INSERT INTO Users (Email,PasswordHash,Role,IsActive,FailedLoginAttempts,LockoutEnd,MustChangePassword,RecoveryCode) VALUES ('qa.p29d@qa-nodaly.test',@pw,'Patient',1,0,NULL,0,REPLACE(UUID(),'-',''));
SET @p29du = LAST_INSERT_ID();
INSERT INTO Patients (FullName,Birthdate,Sex,ContactNumber,Address,UserId) VALUES ('QA F06 Patient 29D','1990-01-15','Female','09170000001','Fictional QA address',@p29du);
SET @p29d = LAST_INSERT_ID();
INSERT INTO Appointments (PatientId,DoctorId,AppointmentDate,AppointmentTime,Reason,Status,ApprovedByClinicId) VALUES (@p29d,@d29a,DATE_ADD(@t, INTERVAL -1 DAY),'09:00:00','QA-29-D','Approved',@ca);
SET @a29d = LAST_INSERT_ID();
INSERT INTO Users (Email,PasswordHash,Role,IsActive,FailedLoginAttempts,LockoutEnd,MustChangePassword,RecoveryCode) VALUES ('qa.p29e@qa-nodaly.test',@pw,'Patient',1,0,NULL,0,REPLACE(UUID(),'-',''));
SET @p29eu = LAST_INSERT_ID();
INSERT INTO Patients (FullName,Birthdate,Sex,ContactNumber,Address,UserId) VALUES ('QA F06 Patient 29E','1990-01-15','Female','09170000001','Fictional QA address',@p29eu);
SET @p29e = LAST_INSERT_ID();
INSERT INTO Appointments (PatientId,DoctorId,AppointmentDate,AppointmentTime,Reason,Status,ApprovedByClinicId) VALUES (@p29e,@d29a,@t,'11:00:00','QA-29-E','Completed',@ca);
SET @a29e = LAST_INSERT_ID();
INSERT INTO ConsultationRecords (AppointmentId,ConsultationDate,Diagnosis,TreatmentNotes) VALUES (@a29e,CAST(@t AS DATE),'QA diagnosis','QA notes');
INSERT INTO Users (Email,PasswordHash,Role,IsActive,FailedLoginAttempts,LockoutEnd,MustChangePassword,RecoveryCode) VALUES ('qa.p29f@qa-nodaly.test',@pw,'Patient',1,0,NULL,0,REPLACE(UUID(),'-',''));
SET @p29fu = LAST_INSERT_ID();
INSERT INTO Patients (FullName,Birthdate,Sex,ContactNumber,Address,UserId) VALUES ('QA F06 Patient 29F','1990-01-15','Female','09170000001','Fictional QA address',@p29fu);
SET @p29f = LAST_INSERT_ID();
INSERT INTO Appointments (PatientId,DoctorId,AppointmentDate,AppointmentTime,Reason,Status,ApprovedByClinicId) VALUES (@p29f,@d29a,DATE_ADD(@t, INTERVAL 1 DAY),'10:00:00','QA-29-F','Cancelled',NULL);
SET @a29f = LAST_INSERT_ID();
INSERT INTO Users (Email,PasswordHash,Role,IsActive,FailedLoginAttempts,LockoutEnd,MustChangePassword,RecoveryCode) VALUES ('qa.p29g@qa-nodaly.test',@pw,'Patient',1,0,NULL,0,REPLACE(UUID(),'-',''));
SET @p29gu = LAST_INSERT_ID();
INSERT INTO Patients (FullName,Birthdate,Sex,ContactNumber,Address,UserId) VALUES ('QA F06 Patient 29G','1990-01-15','Female','09170000001','Fictional QA address',@p29gu);
SET @p29g = LAST_INSERT_ID();
INSERT INTO Appointments (PatientId,DoctorId,AppointmentDate,AppointmentTime,Reason,Status,ApprovedByClinicId) VALUES (@p29g,@d29b,DATE_ADD(@t, INTERVAL 1 DAY),'09:00:00','QA-29-G','Approved',@ca);
SET @a29g = LAST_INSERT_ID();
INSERT INTO Users (Email,PasswordHash,Role,IsActive,FailedLoginAttempts,LockoutEnd,MustChangePassword,RecoveryCode) VALUES ('f06.doc30a@qa-f06.test',@pw,'Doctor',1,0,NULL,0,REPLACE(UUID(),'-',''));
SET @d30au = LAST_INSERT_ID();
INSERT INTO Doctors (FullName,Specialization,LicenseNumber,ContactNumber,UserId,ClinicId,ApprovalStatus) VALUES ('QA F06 Doctor 30A','Family Medicine','QA-NODALY-d30a','09170000000',@d30au,@ca,'Approved');
SET @d30a = LAST_INSERT_ID();
INSERT INTO Users (Email,PasswordHash,Role,IsActive,FailedLoginAttempts,LockoutEnd,MustChangePassword,RecoveryCode) VALUES ('qa.d30b@qa-nodaly.test',@pw,'Doctor',1,0,NULL,0,REPLACE(UUID(),'-',''));
SET @d30bu = LAST_INSERT_ID();
INSERT INTO Doctors (FullName,Specialization,LicenseNumber,ContactNumber,UserId,ClinicId,ApprovalStatus) VALUES ('QA F06 Doctor 30B','Family Medicine','QA-NODALY-d30b','09170000000',@d30bu,@ca,'Approved');
SET @d30b = LAST_INSERT_ID();
INSERT INTO Users (Email,PasswordHash,Role,IsActive,FailedLoginAttempts,LockoutEnd,MustChangePassword,RecoveryCode) VALUES ('qa.p30a@qa-nodaly.test',@pw,'Patient',1,0,NULL,0,REPLACE(UUID(),'-',''));
SET @p30au = LAST_INSERT_ID();
INSERT INTO Patients (FullName,Birthdate,Sex,ContactNumber,Address,UserId) VALUES ('QA F06 Patient 30A','1990-01-15','Female','09170000001','Fictional QA address',@p30au);
SET @p30a = LAST_INSERT_ID();
INSERT INTO Users (Email,PasswordHash,Role,IsActive,FailedLoginAttempts,LockoutEnd,MustChangePassword,RecoveryCode) VALUES ('qa.p30b@qa-nodaly.test',@pw,'Patient',1,0,NULL,0,REPLACE(UUID(),'-',''));
SET @p30bu = LAST_INSERT_ID();
INSERT INTO Patients (FullName,Birthdate,Sex,ContactNumber,Address,UserId) VALUES ('QA F06 Patient 30B','1990-01-15','Female','09170000001','Fictional QA address',@p30bu);
SET @p30b = LAST_INSERT_ID();
INSERT INTO Appointments (PatientId,DoctorId,AppointmentDate,AppointmentTime,Reason,Status,ApprovedByClinicId) VALUES (@p30a,@d30a,@t,'09:00:00','QA-30-0','Approved',@ca);
SET @a300 = LAST_INSERT_ID();
INSERT INTO ConsultationRecords (AppointmentId,ConsultationDate,Diagnosis,TreatmentNotes) VALUES (@a300,CAST(@t AS DATE),'QA diagnosis','QA notes');
INSERT INTO Appointments (PatientId,DoctorId,AppointmentDate,AppointmentTime,Reason,Status,ApprovedByClinicId) VALUES (@p30b,@d30a,@t,'10:00:00','QA-30-1','Approved',@ca);
SET @a301 = LAST_INSERT_ID();
INSERT INTO Appointments (PatientId,DoctorId,AppointmentDate,AppointmentTime,Reason,Status,ApprovedByClinicId) VALUES (@p30a,@d30a,DATE_ADD(@t, INTERVAL -1 DAY),'09:00:00','QA-30-2','Approved',@ca);
SET @a302 = LAST_INSERT_ID();
INSERT INTO Appointments (PatientId,DoctorId,AppointmentDate,AppointmentTime,Reason,Status,ApprovedByClinicId) VALUES (@p30a,@d30a,DATE_ADD(@t, INTERVAL 1 DAY),'09:00:00','QA-30-3','Approved',@ca);
SET @a303 = LAST_INSERT_ID();
INSERT INTO Appointments (PatientId,DoctorId,AppointmentDate,AppointmentTime,Reason,Status,ApprovedByClinicId) VALUES (@p30b,@d30a,DATE_ADD(@t, INTERVAL 2 DAY),'09:00:00','QA-30-4','Pending',NULL);
SET @a304 = LAST_INSERT_ID();
INSERT INTO Appointments (PatientId,DoctorId,AppointmentDate,AppointmentTime,Reason,Status,ApprovedByClinicId) VALUES (@p30a,@d30a,DATE_ADD(@t, INTERVAL -3 DAY),'09:00:00','QA-30-5','Completed',@ca);
SET @a305 = LAST_INSERT_ID();
INSERT INTO ConsultationRecords (AppointmentId,ConsultationDate,Diagnosis,TreatmentNotes) VALUES (@a305,DATE_ADD(@t, INTERVAL -3 DAY),'QA diagnosis','QA notes');
INSERT INTO Appointments (PatientId,DoctorId,AppointmentDate,AppointmentTime,Reason,Status,ApprovedByClinicId) VALUES (@p30a,@d30a,DATE_ADD(@t, INTERVAL -4 DAY),'09:00:00','QA-30-6','Completed',@ca);
SET @a306 = LAST_INSERT_ID();
INSERT INTO ConsultationRecords (AppointmentId,ConsultationDate,Diagnosis,TreatmentNotes) VALUES (@a306,DATE_ADD(@t, INTERVAL -4 DAY),'QA diagnosis','QA notes');
INSERT INTO Appointments (PatientId,DoctorId,AppointmentDate,AppointmentTime,Reason,Status,ApprovedByClinicId) VALUES (@p30b,@d30a,DATE_ADD(@t, INTERVAL -5 DAY),'09:00:00','QA-30-7','Completed',@ca);
SET @a307 = LAST_INSERT_ID();
INSERT INTO ConsultationRecords (AppointmentId,ConsultationDate,Diagnosis,TreatmentNotes) VALUES (@a307,DATE_ADD(@t, INTERVAL -5 DAY),'QA diagnosis','QA notes');
INSERT INTO Appointments (PatientId,DoctorId,AppointmentDate,AppointmentTime,Reason,Status,ApprovedByClinicId) VALUES (@p30b,@d30a,DATE_ADD(@t, INTERVAL 3 DAY),'09:00:00','QA-30-8','Cancelled',NULL);
SET @a308 = LAST_INSERT_ID();
INSERT INTO Appointments (PatientId,DoctorId,AppointmentDate,AppointmentTime,Reason,Status,ApprovedByClinicId) VALUES (@p30b,@d30b,@t,'09:00:00','QA-30-9','Approved',@ca);
SET @a309 = LAST_INSERT_ID();
INSERT INTO Users (Email,PasswordHash,Role,IsActive,FailedLoginAttempts,LockoutEnd,MustChangePassword,RecoveryCode) VALUES ('QA-AUDIT-MATCH@example.test',@pw,'Admin',1,0,NULL,0,REPLACE(UUID(),'-',''));
SET @auditu = LAST_INSERT_ID();
INSERT INTO Admins (FullName,UserId) VALUES ('QA Audit Actor',@auditu);
INSERT INTO ActivityLogs (UserId,Action,ActionTime) VALUES (@admin,'QA-AUDIT-MATCH',UTC_TIMESTAMP(6)-INTERVAL 3 SECOND),(@auditu,'QA other',UTC_TIMESTAMP(6)-INTERVAL 2 SECOND),(@admin,'QA unrelated action',UTC_TIMESTAMP(6)-INTERVAL 1 SECOND);
INSERT INTO ActivityLogs (UserId,Action,ActionTime) VALUES
(@admin,'QA-PAGE-01',UTC_TIMESTAMP(6)-INTERVAL 59 MINUTE),
(@admin,'QA-PAGE-02',UTC_TIMESTAMP(6)-INTERVAL 58 MINUTE),
(@admin,'QA-PAGE-03',UTC_TIMESTAMP(6)-INTERVAL 57 MINUTE),
(@admin,'QA-PAGE-04',UTC_TIMESTAMP(6)-INTERVAL 56 MINUTE),
(@admin,'QA-PAGE-05',UTC_TIMESTAMP(6)-INTERVAL 55 MINUTE),
(@admin,'QA-PAGE-06',UTC_TIMESTAMP(6)-INTERVAL 54 MINUTE),
(@admin,'QA-PAGE-07',UTC_TIMESTAMP(6)-INTERVAL 53 MINUTE),
(@admin,'QA-PAGE-08',UTC_TIMESTAMP(6)-INTERVAL 52 MINUTE),
(@admin,'QA-PAGE-09',UTC_TIMESTAMP(6)-INTERVAL 51 MINUTE),
(@admin,'QA-PAGE-10',UTC_TIMESTAMP(6)-INTERVAL 50 MINUTE),
(@admin,'QA-PAGE-11',UTC_TIMESTAMP(6)-INTERVAL 49 MINUTE),
(@admin,'QA-PAGE-12',UTC_TIMESTAMP(6)-INTERVAL 48 MINUTE),
(@admin,'QA-PAGE-13',UTC_TIMESTAMP(6)-INTERVAL 47 MINUTE),
(@admin,'QA-PAGE-14',UTC_TIMESTAMP(6)-INTERVAL 46 MINUTE),
(@admin,'QA-PAGE-15',UTC_TIMESTAMP(6)-INTERVAL 45 MINUTE),
(@admin,'QA-PAGE-16',UTC_TIMESTAMP(6)-INTERVAL 44 MINUTE),
(@admin,'QA-PAGE-17',UTC_TIMESTAMP(6)-INTERVAL 43 MINUTE),
(@admin,'QA-PAGE-18',UTC_TIMESTAMP(6)-INTERVAL 42 MINUTE),
(@admin,'QA-PAGE-19',UTC_TIMESTAMP(6)-INTERVAL 41 MINUTE),
(@admin,'QA-PAGE-20',UTC_TIMESTAMP(6)-INTERVAL 40 MINUTE),
(@admin,'QA-PAGE-21',UTC_TIMESTAMP(6)-INTERVAL 39 MINUTE),
(@admin,'QA-PAGE-22',UTC_TIMESTAMP(6)-INTERVAL 38 MINUTE),
(@admin,'QA-PAGE-23',UTC_TIMESTAMP(6)-INTERVAL 37 MINUTE),
(@admin,'QA-PAGE-24',UTC_TIMESTAMP(6)-INTERVAL 36 MINUTE),
(@admin,'QA-PAGE-25',UTC_TIMESTAMP(6)-INTERVAL 35 MINUTE),
(@admin,'QA-PAGE-26',UTC_TIMESTAMP(6)-INTERVAL 34 MINUTE),
(@admin,'QA-PAGE-27',UTC_TIMESTAMP(6)-INTERVAL 33 MINUTE),
(@admin,'QA-PAGE-28',UTC_TIMESTAMP(6)-INTERVAL 32 MINUTE),
(@admin,'QA-PAGE-29',UTC_TIMESTAMP(6)-INTERVAL 31 MINUTE),
(@admin,'QA-PAGE-30',UTC_TIMESTAMP(6)-INTERVAL 30 MINUTE),
(@admin,'QA-PAGE-31',UTC_TIMESTAMP(6)-INTERVAL 29 MINUTE),
(@admin,'QA-PAGE-32',UTC_TIMESTAMP(6)-INTERVAL 28 MINUTE),
(@admin,'QA-PAGE-33',UTC_TIMESTAMP(6)-INTERVAL 27 MINUTE),
(@admin,'QA-PAGE-34',UTC_TIMESTAMP(6)-INTERVAL 26 MINUTE),
(@admin,'QA-PAGE-35',UTC_TIMESTAMP(6)-INTERVAL 25 MINUTE),
(@admin,'QA-PAGE-36',UTC_TIMESTAMP(6)-INTERVAL 24 MINUTE),
(@admin,'QA-PAGE-37',UTC_TIMESTAMP(6)-INTERVAL 23 MINUTE),
(@admin,'QA-PAGE-38',UTC_TIMESTAMP(6)-INTERVAL 22 MINUTE),
(@admin,'QA-PAGE-39',UTC_TIMESTAMP(6)-INTERVAL 21 MINUTE),
(@admin,'QA-PAGE-40',UTC_TIMESTAMP(6)-INTERVAL 20 MINUTE),
(@admin,'QA-PAGE-41',UTC_TIMESTAMP(6)-INTERVAL 19 MINUTE),
(@admin,'QA-PAGE-42',UTC_TIMESTAMP(6)-INTERVAL 18 MINUTE),
(@admin,'QA-PAGE-43',UTC_TIMESTAMP(6)-INTERVAL 17 MINUTE),
(@admin,'QA-PAGE-44',UTC_TIMESTAMP(6)-INTERVAL 16 MINUTE),
(@admin,'QA-PAGE-45',UTC_TIMESTAMP(6)-INTERVAL 15 MINUTE),
(@admin,'QA-PAGE-46',UTC_TIMESTAMP(6)-INTERVAL 14 MINUTE),
(@admin,'QA-PAGE-47',UTC_TIMESTAMP(6)-INTERVAL 13 MINUTE),
(@admin,'QA-PAGE-48',UTC_TIMESTAMP(6)-INTERVAL 12 MINUTE),
(@admin,'QA-PAGE-49',UTC_TIMESTAMP(6)-INTERVAL 11 MINUTE),
(@admin,'QA-PAGE-50',UTC_TIMESTAMP(6)-INTERVAL 10 MINUTE),
(@admin,'QA-PAGE-51',UTC_TIMESTAMP(6)-INTERVAL 9 MINUTE);
COMMIT;
-- Verify the common fixture and its clinic association before launching NUnit.
SELECT u.Email, d.FullName, d.ApprovalStatus, c.ClinicName, cu.Email AS ClinicEmail,
       ds.DayOfWeek, ds.StartTime, ds.EndTime, ds.SlotDurationMinutes, ds.IsActive
FROM Doctors d JOIN Users u ON u.Id=d.UserId JOIN Clinics c ON c.Id=d.ClinicId
JOIN Users cu ON cu.Id=c.UserId JOIN DoctorSchedules ds ON ds.DoctorId=d.Id
WHERE u.Email='qa.common.doctor@qa-nodaly.test';
SELECT Email, Role, IsActive, MustChangePassword FROM Users
WHERE Email LIKE '%@qa-nodaly.test' OR Email LIKE '%@qa-f06.test';
