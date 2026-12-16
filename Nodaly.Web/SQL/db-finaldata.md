-- RUN ON DEMO DAY

USE clinic_db;

-- Gives Gomez an approved visit dated yesterday. The seeded approved visits are all
-- in the future and a future visit can't be completed, so this is the one the doctor completes live.
INSERT INTO Appointments (PatientId, DoctorId, AppointmentDate, AppointmentTime, Reason, Status, ApprovedByClinicId, CreatedAt)
SELECT p.Id, d.Id, DATE_SUB(CURDATE(), INTERVAL 1 DAY), '10:00:00',
       'Follow-up consultation (ready for the doctor to complete)', 'Approved', d.ClinicId, NOW() - INTERVAL 5 DAY
FROM Patients p
JOIN Users up ON up.Id = p.UserId AND up.Email = 'patient3@demo.nodaly.ph'
JOIN Doctors d ON d.LicenseNumber = 'PRC-MD-0102345';

-- The new name rule rejects periods, so "Dr. " would block any doctor profile save
UPDATE Doctors SET FullName = TRIM(REPLACE(FullName, 'Dr. ', '')) WHERE Id > 0 AND FullName LIKE 'Dr. %';

-- RUN TO CLEAR TABLES

USE clinic_db;

SET FOREIGN_KEY_CHECKS = 0;

TRUNCATE TABLE ConsultationRecords;
TRUNCATE TABLE Appointments;
TRUNCATE TABLE DoctorScheduleBlocks;
TRUNCATE TABLE DoctorSchedules;
TRUNCATE TABLE ActivityLogs;
TRUNCATE TABLE Doctors;
TRUNCATE TABLE Patients;
TRUNCATE TABLE Clinics;
TRUNCATE TABLE Admins;
TRUNCATE TABLE Users;

SET FOREIGN_KEY_CHECKS = 1;

-- check: every table should show 0
SELECT 'Users' AS TableName, COUNT(*) AS Rows_ FROM Users
UNION ALL SELECT 'Admins', COUNT(*) FROM Admins
UNION ALL SELECT 'Clinics', COUNT(*) FROM Clinics
UNION ALL SELECT 'Doctors', COUNT(*) FROM Doctors
UNION ALL SELECT 'Patients', COUNT(*) FROM Patients
UNION ALL SELECT 'DoctorSchedules', COUNT(*) FROM DoctorSchedules
UNION ALL SELECT 'DoctorScheduleBlocks', COUNT(*) FROM DoctorScheduleBlocks
UNION ALL SELECT 'Appointments', COUNT(*) FROM Appointments
UNION ALL SELECT 'ConsultationRecords', COUNT(*) FROM ConsultationRecords
UNION ALL SELECT 'ActivityLogs', COUNT(*) FROM ActivityLogs;

-- TO CLEAR TABLES HA

USE clinic_db;

-- ============================================================
-- NODALY DEMO SEED DATA
-- Password for EVERY account: Pass1234
-- Needs: the original tables + the flexible-scheduling migration
-- + the Users.RecoveryCode column (already in a fresh schema; on an older one run once:
--   ALTER TABLE Users ADD COLUMN RecoveryCode VARCHAR(32) NULL;)
-- Every account has its own recovery code for Forgot Password; the VERIFY query at the end lists them.
-- Run once on a fresh/test database. Dates are relative to today,
-- so upcoming appointments always line up with the schedules.
-- To remove everything again, run the cleanup script.
-- ============================================================

-- ------------------------------------------------------------
-- 0. Date helpers (next weekday strictly after today; Monday = 0)
-- ------------------------------------------------------------
SET @today    = CURDATE();
SET @next_mon = DATE_ADD(@today, INTERVAL ((7 + 0 - WEEKDAY(@today) - 1) % 7 + 1) DAY);
SET @next_tue = DATE_ADD(@today, INTERVAL ((7 + 1 - WEEKDAY(@today) - 1) % 7 + 1) DAY);
SET @next_wed = DATE_ADD(@today, INTERVAL ((7 + 2 - WEEKDAY(@today) - 1) % 7 + 1) DAY);
SET @next_thu = DATE_ADD(@today, INTERVAL ((7 + 3 - WEEKDAY(@today) - 1) % 7 + 1) DAY);
SET @next_fri = DATE_ADD(@today, INTERVAL ((7 + 4 - WEEKDAY(@today) - 1) % 7 + 1) DAY);
SET @next_sat = DATE_ADD(@today, INTERVAL ((7 + 5 - WEEKDAY(@today) - 1) % 7 + 1) DAY);

-- ------------------------------------------------------------
-- 1. Users (3 admins, 3 clinics, 3 doctors, 3 patients)
-- ------------------------------------------------------------
INSERT INTO Users (Email, PasswordHash, Role, IsActive, CreatedAt, RecoveryCode) VALUES
('admin1@demo.nodaly.ph',   'AQAAAAIAAYagAAAAEMsDwQ3dpEUQ4T++xUb3KwyjLLuLzmFeqtUqyQFXFiiVl5UkPw64RYVWdWc5DnTD4w==',   'Admin',   1, NOW() - INTERVAL 90 DAY, 'HzkizauMkDqBaMjy'),
('admin2@demo.nodaly.ph',   'AQAAAAIAAYagAAAAECcdMpdOvPQvUCEbqY0Xvb8m1VrzHEqBf0AbzYy9ePPQ7MypBYIcKcdIcNxiFXb9xQ==',   'Admin',   1, NOW() - INTERVAL 90 DAY, 'YdeWCBkY4fbwauYJ'),
('admin3@demo.nodaly.ph',   'AQAAAAIAAYagAAAAEKMACFviJGn2OlwEtlb9rS50+yblFneZSRxsAH4o/vZdKZndCspAAQBX3b7bLpj1tQ==',   'Admin',   1, NOW() - INTERVAL 90 DAY, 'VfnNxYvdqPLwVCWX'),
('clinic1@demo.nodaly.ph',  'AQAAAAIAAYagAAAAEEf4Awy9ewbTV7YK8OSXjqUKB7+S67uhCtm84uBaFkU090NM4Qxli7iRIO9qYP/FHA==',  'Clinic',  1, NOW() - INTERVAL 45 DAY, '6kgLXWjCeRCD6RtX'),
('clinic2@demo.nodaly.ph',  'AQAAAAIAAYagAAAAEOCmo5euCRJHcAmcKoMUflxDUsYWO0TN6bO04C4j9cti8adYBHDctN94qojyYq/dsA==',  'Clinic',  1, NOW() - INTERVAL 44 DAY, 'jErY3dBxEEabKY3n'),
('clinic3@demo.nodaly.ph',  'AQAAAAIAAYagAAAAEEazueXoWpw5f27NUl9xl+j9blLoCPgFC4JvOF2AgHuBdLFi0n5AcJGAwDPp2IWEIQ==',  'Clinic',  1, NOW() - INTERVAL 43 DAY, 'dGsHL7K5CccQhEvB'),
('doctor1@demo.nodaly.ph',  'AQAAAAIAAYagAAAAECEYuBl0gHH41brFHAIitM9v3HVpz3k97JupCT5XrN6ssFN08eQrO1encSXVd1/ElA==',  'Doctor',  1, NOW() - INTERVAL 40 DAY, 'kvKuGzeJTzJYsx9B'),
('doctor2@demo.nodaly.ph',  'AQAAAAIAAYagAAAAEFvMcNM2pInMwwG1JOdwKn/sRtoRsvz5vx1y8Uu4hKfjbUyL1SPbToheclpLRkVijQ==',  'Doctor',  1, NOW() - INTERVAL 39 DAY, 'M2RadZKqzepBYssA'),
('doctor3@demo.nodaly.ph',  'AQAAAAIAAYagAAAAEID6opYt5WwM1QCjD1gCFFplxV93vZbem3XHqwaLv1OsQl4qsFwmt6e/sQLr5iONQg==',  'Doctor',  1, NOW() - INTERVAL 38 DAY, '4ixfb9FnUTbGg9FU'),
('patient1@demo.nodaly.ph', 'AQAAAAIAAYagAAAAEHE12EFAalfs0yWk1H4EpLdstPlInK5n7zsypLzGsDeZUpjVtXIDISiNPKjpKTIglQ==', 'Patient', 1, NOW() - INTERVAL 30 DAY, 'Rhuv43iiNwybBkXi'),
('patient2@demo.nodaly.ph', 'AQAAAAIAAYagAAAAEFu6DJSXMifbTHXJlW23hgHzWLIzZDCinyRrLrBJW+zHlAooqtEu/oZl/8FJSh2k7Q==', 'Patient', 1, NOW() - INTERVAL 29 DAY, 'GRw5iJv4m7PNLB6X'),
('patient3@demo.nodaly.ph', 'AQAAAAIAAYagAAAAENqbZXsDuJLSQvVg5pjFKigxCXzeKDpD6+FINOPZ5ood4tFFZwbY9H6uxBcyrCv2NA==', 'Patient', 1, NOW() - INTERVAL 28 DAY, 'RazKf8vT8TjrVCQi');

SET @u_admin1   = (SELECT Id FROM Users WHERE Email = 'admin1@demo.nodaly.ph');
SET @u_admin2   = (SELECT Id FROM Users WHERE Email = 'admin2@demo.nodaly.ph');
SET @u_admin3   = (SELECT Id FROM Users WHERE Email = 'admin3@demo.nodaly.ph');
SET @u_clinic1  = (SELECT Id FROM Users WHERE Email = 'clinic1@demo.nodaly.ph');
SET @u_clinic2  = (SELECT Id FROM Users WHERE Email = 'clinic2@demo.nodaly.ph');
SET @u_clinic3  = (SELECT Id FROM Users WHERE Email = 'clinic3@demo.nodaly.ph');
SET @u_doctor1  = (SELECT Id FROM Users WHERE Email = 'doctor1@demo.nodaly.ph');
SET @u_doctor2  = (SELECT Id FROM Users WHERE Email = 'doctor2@demo.nodaly.ph');
SET @u_doctor3  = (SELECT Id FROM Users WHERE Email = 'doctor3@demo.nodaly.ph');
SET @u_patient1 = (SELECT Id FROM Users WHERE Email = 'patient1@demo.nodaly.ph');
SET @u_patient2 = (SELECT Id FROM Users WHERE Email = 'patient2@demo.nodaly.ph');
SET @u_patient3 = (SELECT Id FROM Users WHERE Email = 'patient3@demo.nodaly.ph');

-- ------------------------------------------------------------
-- 2. Admin profiles
-- ------------------------------------------------------------
INSERT INTO Admins (FullName, ContactNumber, UserId) VALUES
('Maria Isabel Reyes',  '09171000001', @u_admin1),
('Jose Antonio Santos', '09171000002', @u_admin2),
('Katrina Louise Cruz', '09171000003', @u_admin3);

-- ------------------------------------------------------------
-- 3. Clinics (all approved, so every clinic account can sign in)
-- ------------------------------------------------------------
INSERT INTO Clinics
    (ClinicName, ContactPerson, ContactNumber, Address, BusinessPermitNumber,
     ApplicationStatus, DateApplied, DateReviewed, UserId)
VALUES
('Visayas Family Care Clinic',      'Ramon Villanueva',    '09322000001',
 '123 Osmena Boulevard, Cebu City, Cebu',                 'BP-2026-CEB-0001',
 'Approved', NOW() - INTERVAL 45 DAY, NOW() - INTERVAL 44 DAY, @u_clinic1),
('Mactan Medical & Diagnostic Center', 'Elena Marie Torres', '09322000002',
 '45 M.L. Quezon National Highway, Lapu-Lapu City, Cebu',  'BP-2026-LLC-0002',
 'Approved', NOW() - INTERVAL 44 DAY, NOW() - INTERVAL 43 DAY, @u_clinic2),
('Mandaue Wellness & Skin Clinic',  'Carlos Dela Pena',    '09322000003',
 '8 A.S. Fortuna Street, Mandaue City, Cebu',             'BP-2026-MDE-0003',
 'Approved', NOW() - INTERVAL 43 DAY, NOW() - INTERVAL 42 DAY, @u_clinic3);

SET @clinic1 = (SELECT Id FROM Clinics WHERE BusinessPermitNumber = 'BP-2026-CEB-0001');
SET @clinic2 = (SELECT Id FROM Clinics WHERE BusinessPermitNumber = 'BP-2026-LLC-0002');
SET @clinic3 = (SELECT Id FROM Clinics WHERE BusinessPermitNumber = 'BP-2026-MDE-0003');

-- ------------------------------------------------------------
-- 4. Doctors (one per clinic, all approved)
-- ------------------------------------------------------------
INSERT INTO Doctors
    (FullName, Specialization, LicenseNumber, ContactNumber, UserId, ClinicId, ApprovalStatus)
VALUES
('Dr. Patricia Anne Gomez', 'Family Medicine',   'PRC-MD-0102345', '09453000001', @u_doctor1, @clinic1, 'Approved'),
('Dr. Miguel Angelo Tan',   'Internal Medicine', 'PRC-MD-0102346', '09453000002', @u_doctor2, @clinic2, 'Approved'),
('Dr. Sofia Isabel Navarro','Dermatology',       'PRC-MD-0102347', '09453000003', @u_doctor3, @clinic3, 'Approved');

SET @doc1 = (SELECT Id FROM Doctors WHERE LicenseNumber = 'PRC-MD-0102345');
SET @doc2 = (SELECT Id FROM Doctors WHERE LicenseNumber = 'PRC-MD-0102346');
SET @doc3 = (SELECT Id FROM Doctors WHERE LicenseNumber = 'PRC-MD-0102347');

-- ------------------------------------------------------------
-- 5. Patients
-- ------------------------------------------------------------
INSERT INTO Patients (FullName, Birthdate, Sex, ContactNumber, Address, UserId) VALUES
('Juan Miguel Dela Cruz',  '1992-03-14', 'Male',   '09564000001', '27 Colon Street, Cebu City, Cebu',              @u_patient1),
('Angelica Mae Bautista',  '1998-07-22', 'Female', '09564000002', 'Blk 4 Lot 12, Pusok, Lapu-Lapu City, Cebu',     @u_patient2),
('Roberto Jose Alcantara', '1975-11-05', 'Male',   '09564000003', '19 Centro, Subangdaku, Mandaue City, Cebu',     @u_patient3);

SET @pat1 = (SELECT Id FROM Patients WHERE UserId = @u_patient1);
SET @pat2 = (SELECT Id FROM Patients WHERE UserId = @u_patient2);
SET @pat3 = (SELECT Id FROM Patients WHERE UserId = @u_patient3);

-- ------------------------------------------------------------
-- 6. Doctor schedules
--    Columns: DoctorId, DayOfWeek, SpecificDate, StartTime, EndTime,
--             SlotDurationMinutes, EffectiveFrom, EffectiveUntil, IsActive
-- ------------------------------------------------------------
INSERT INTO DoctorSchedules
    (DoctorId, DayOfWeek, SpecificDate, StartTime, EndTime, SlotDurationMinutes, EffectiveFrom, EffectiveUntil, IsActive)
VALUES
-- Dr. Gomez: weekly + one extra Saturday clinic (one specific date)
(@doc1, 'Monday',    NULL,      '09:00:00', '12:00:00', 30, NULL, NULL, 1),
(@doc1, 'Wednesday', NULL,      '13:00:00', '17:00:00', 30, NULL, NULL, 1),
(@doc1, 'Friday',    NULL,      '09:00:00', '15:00:00', 30, NULL, NULL, 1),
(@doc1, NULL,        @next_sat, '08:00:00', '12:00:00', 30, NULL, NULL, 1),
-- Dr. Tan: 20-minute slots on Thursday, a schedule that ends in 30 days, and one that is switched off
(@doc2, 'Tuesday',   NULL,      '10:00:00', '16:00:00', 30, NULL, NULL, 1),
(@doc2, 'Thursday',  NULL,      '08:00:00', '12:00:00', 20, NULL, NULL, 1),
(@doc2, 'Monday',    NULL,      '14:00:00', '17:00:00', 30, NULL, DATE_ADD(@today, INTERVAL 30 DAY), 1),
(@doc2, 'Friday',    NULL,      '09:00:00', '12:00:00', 30, NULL, NULL, 0),
-- Dr. Navarro: weekly + one special Monday morning (replaces her normal Monday on that date)
(@doc3, 'Monday',    NULL,      '13:00:00', '17:00:00', 30, NULL, NULL, 1),
(@doc3, 'Thursday',  NULL,      '09:00:00', '12:00:00', 30, NULL, NULL, 1),
(@doc3, 'Friday',    NULL,      '13:00:00', '16:00:00', 30, NULL, NULL, 1),
(@doc3, NULL,        DATE_ADD(@next_mon, INTERVAL 14 DAY), '09:00:00', '11:00:00', 30, NULL, NULL, 1);

-- ------------------------------------------------------------
-- 7. Blocked periods (hospital duty, conference, ...)
-- ------------------------------------------------------------
INSERT INTO DoctorScheduleBlocks (DoctorId, BlockDate, StartTime, EndTime, Reason) VALUES
(@doc1, DATE_ADD(@next_fri, INTERVAL 7 DAY), '12:00:00', '13:00:00', 'Hospital Duty'),
(@doc2, @next_thu,                           '08:00:00', '10:00:00', 'Hospital Duty'),
(@doc3, DATE_ADD(@next_thu, INTERVAL 7 DAY), '00:00:00', '23:59:00', 'Dermatology Conference');

-- ------------------------------------------------------------
-- 8. Appointments (all five statuses, all dates match the schedules above)
-- ------------------------------------------------------------
INSERT INTO Appointments
    (PatientId, DoctorId, AppointmentDate, AppointmentTime, Reason, Status, ApprovedByClinicId, CreatedAt)
VALUES
-- Completed (will have consultation records)
(@pat1, @doc1, DATE_SUB(@next_mon, INTERVAL 14 DAY), '09:30:00', 'Persistent cough and mild fever for 5 days',          'Completed', @clinic1, TIMESTAMP(DATE_SUB(@next_mon, INTERVAL 18 DAY), '08:30:00')),
(@pat2, @doc1, DATE_SUB(@next_fri, INTERVAL 14 DAY), '10:00:00', 'Annual physical examination',                         'Completed', @clinic1, TIMESTAMP(DATE_SUB(@next_fri, INTERVAL 19 DAY), '14:10:00')),
(@pat3, @doc2, DATE_SUB(@next_tue, INTERVAL 14 DAY), '10:30:00', 'Chest tightness and shortness of breath',             'Completed', @clinic2, TIMESTAMP(DATE_SUB(@next_tue, INTERVAL 17 DAY), '09:45:00')),
(@pat2, @doc3, DATE_SUB(@next_thu, INTERVAL 14 DAY), '09:30:00', 'Persistent acne and skin irritation',                 'Completed', @clinic3, TIMESTAMP(DATE_SUB(@next_thu, INTERVAL 16 DAY), '16:20:00')),
(@pat1, @doc3, DATE_SUB(@next_mon, INTERVAL 14 DAY), '14:00:00', 'Mole check on the left shoulder',                     'Completed', @clinic3, TIMESTAMP(DATE_SUB(@next_mon, INTERVAL 17 DAY), '11:05:00')),
-- Approved (upcoming)
(@pat1, @doc1, @next_wed, '14:00:00', 'Follow-up check-up after bronchitis treatment',                                   'Approved',  @clinic1, NOW() - INTERVAL 3 DAY),
(@pat3, @doc2, @next_tue, '11:00:00', 'Blood pressure monitoring follow-up',                                             'Approved',  @clinic2, NOW() - INTERVAL 4 DAY),
(@pat2, @doc3, @next_thu, '10:00:00', 'Acne treatment follow-up',                                                        'Approved',  @clinic3, NOW() - INTERVAL 2 DAY),
(@pat1, @doc3, @next_fri, '14:00:00', 'Skin allergy consultation (walk-in booked by the clinic)',                        'Approved',  @clinic3, NOW() - INTERVAL 1 DAY),
(@pat3, @doc3, DATE_ADD(@next_mon, INTERVAL 14 DAY), '09:30:00', 'Skin check (special Monday morning session)',          'Approved',  @clinic3, NOW() - INTERVAL 1 DAY),
-- Approved but now inside Dr. Tan's hospital-duty block: shows up under "needs review" on Clinic 2 and Admin
(@pat2, @doc2, @next_thu, '08:40:00', 'Dizziness and fatigue',                                                           'Approved',  @clinic2, NOW() - INTERVAL 6 DAY),
-- Pending (waiting for the clinic to approve)
(@pat3, @doc1, @next_fri, '11:00:00', 'Recurring headaches and elevated blood pressure reading',                         'Pending',   NULL,     NOW() - INTERVAL 5 HOUR),
(@pat2, @doc1, @next_sat, '09:00:00', 'Pre-employment medical examination (Saturday clinic)',                            'Pending',   NULL,     NOW() - INTERVAL 3 HOUR),
(@pat1, @doc2, @next_thu, '10:20:00', 'Stomach pain after meals',                                                        'Pending',   NULL,     NOW() - INTERVAL 1 DAY),
(@pat3, @doc3, @next_mon, '15:00:00', 'Skin rash on both arms',                                                          'Pending',   NULL,     NOW() - INTERVAL 2 HOUR),
-- Cancelled
(@pat2, @doc1, @next_mon, '10:30:00', 'Medical certificate for employment',                                              'Cancelled', NULL,     NOW() - INTERVAL 4 DAY);

-- ------------------------------------------------------------
-- 9. Consultation records for the completed appointments
-- ------------------------------------------------------------
INSERT INTO ConsultationRecords (AppointmentId, ConsultationDate, Diagnosis, TreatmentNotes, CreatedAt)
SELECT a.Id, a.AppointmentDate, c.Diagnosis, c.TreatmentNotes,
       TIMESTAMP(a.AppointmentDate, a.AppointmentTime) + INTERVAL 45 MINUTE
FROM (
    SELECT 'Persistent cough and mild fever for 5 days' AS Reason,
           'Acute bronchitis' AS Diagnosis,
           'Prescribed amoxicillin 500 mg three times daily for 7 days and a mucolytic. Advised rest, plenty of fluids, and a follow-up visit if the fever persists.' AS TreatmentNotes
    UNION ALL SELECT 'Annual physical examination',
           'Healthy adult, no abnormal findings',
           'Vital signs and basic laboratory results within normal limits. Advised regular exercise, balanced diet, and a repeat check-up in 12 months.'
    UNION ALL SELECT 'Chest tightness and shortness of breath',
           'Stage 1 hypertension',
           'Blood pressure 145/92. Started amlodipine 5 mg once daily. Advised a low-sodium diet and home blood pressure monitoring. Return in 2 weeks.'
    UNION ALL SELECT 'Persistent acne and skin irritation',
           'Acne vulgaris, moderate',
           'Prescribed topical adapalene at night and benzoyl peroxide in the morning. Advised gentle cleanser, sunscreen, and no picking. Review in 4 weeks.'
    UNION ALL SELECT 'Mole check on the left shoulder',
           'Benign melanocytic nevus',
           'Dermoscopy showed regular borders and even pigmentation. No treatment needed. Advised monitoring for changes and annual skin check.'
) c
JOIN Appointments a ON a.Reason = c.Reason AND a.Status = 'Completed';

-- ------------------------------------------------------------
-- 10. Activity log entries
-- ------------------------------------------------------------
INSERT INTO ActivityLogs (UserId, Action, TableName, RecordId, ActionTime) VALUES
(@u_admin1,  'Approved clinic application: Visayas Family Care Clinic',          'Clinics',   @clinic1, NOW() - INTERVAL 44 DAY),
(@u_admin1,  'Approved clinic application: Mactan Medical & Diagnostic Center',  'Clinics',   @clinic2, NOW() - INTERVAL 43 DAY),
(@u_admin2,  'Approved clinic application: Mandaue Wellness & Skin Clinic',      'Clinics',   @clinic3, NOW() - INTERVAL 42 DAY),
(@u_clinic1, 'Approved doctor registration: Dr. Patricia Anne Gomez',            'Doctors',   @doc1,    NOW() - INTERVAL 40 DAY),
(@u_clinic2, 'Approved doctor registration: Dr. Miguel Angelo Tan',              'Doctors',   @doc2,    NOW() - INTERVAL 39 DAY),
(@u_clinic3, 'Approved doctor registration: Dr. Sofia Isabel Navarro',           'Doctors',   @doc3,    NOW() - INTERVAL 38 DAY),
(@u_clinic1, 'Added schedule for Dr. Patricia Anne Gomez: Monday 09:00-12:00',   'DoctorSchedules', NULL, NOW() - INTERVAL 37 DAY),
(@u_clinic2, 'Added schedule for Dr. Miguel Angelo Tan: Tuesday 10:00-16:00',    'DoctorSchedules', NULL, NOW() - INTERVAL 37 DAY),
(@u_clinic3, 'Added schedule for Dr. Sofia Isabel Navarro: Thursday 09:00-12:00','DoctorSchedules', NULL, NOW() - INTERVAL 36 DAY),
(@u_doctor1, 'Saved consultation record for a completed appointment',            'ConsultationRecords', NULL, NOW() - INTERVAL 14 DAY),
(@u_doctor2, 'Saved consultation record for a completed appointment',            'ConsultationRecords', NULL, NOW() - INTERVAL 14 DAY),
(@u_clinic3, 'Booked walk-in appointment',                                       'Appointments', NULL,   NOW() - INTERVAL 1 DAY),
(@u_clinic2, 'Blocked time for Dr. Miguel Angelo Tan: Hospital Duty',            'DoctorScheduleBlocks', NULL, NOW() - INTERVAL 1 DAY),
(@u_patient1,'Requested an appointment with Dr. Miguel Angelo Tan',              'Appointments', NULL,   NOW() - INTERVAL 1 DAY),
(@u_patient3,'Requested an appointment with Dr. Sofia Isabel Navarro',           'Appointments', NULL,   NOW() - INTERVAL 2 HOUR);

-- ============================================================
-- OPTIONAL: two applicants waiting for approval, so the approval
-- screens have something to approve. They cannot sign in until
-- approved (clinic by an admin, doctor by Visayas Family Care Clinic).
-- Skip this section if you want exactly three accounts per role.
-- ============================================================
INSERT INTO Users (Email, PasswordHash, Role, IsActive, CreatedAt, RecoveryCode) VALUES
('clinic.pending@demo.nodaly.ph', 'AQAAAAIAAYagAAAAEI5QVUx5tQwDnAE5oWbZY//rFsbL7ZwD5cD2UvDuxgPrMzR/J92L32e87G05jm80mQ==', 'Clinic', 1, NOW() - INTERVAL 2 DAY, 'yWhP3GzqgH4yBveM'),
('doctor.pending@demo.nodaly.ph', 'AQAAAAIAAYagAAAAEEvxJteBzAGK0oSohspKjyt6QsZX5p4BoJC05B5n5DRSQaKgVty8To+hlG7OKBh8Yw==', 'Doctor', 1, NOW() - INTERVAL 1 DAY, '2XvjcUMinWx426WL');

INSERT INTO Clinics
    (ClinicName, ContactPerson, ContactNumber, Address, BusinessPermitNumber, ApplicationStatus, DateApplied, UserId)
SELECT 'Cebu Pines Medical Clinic', 'Angelo Rivera', '09322000004',
       '60 Pines Street, Cebu City, Cebu', 'BP-2026-CEB-0004', 'Pending', NOW() - INTERVAL 2 DAY, Id
FROM Users WHERE Email = 'clinic.pending@demo.nodaly.ph';

INSERT INTO Doctors (FullName, Specialization, LicenseNumber, ContactNumber, UserId, ClinicId, ApprovalStatus)
SELECT 'Dr. Rafael Mendoza', 'Cardiology', 'PRC-MD-0104567', '09453000004', Id, @clinic1, 'Pending'
FROM Users WHERE Email = 'doctor.pending@demo.nodaly.ph';

-- ============================================================
-- VERIFY
-- ============================================================
SELECT u.Email, u.Role,
       COALESCE(a.FullName, d.FullName, p.FullName, c.ClinicName) AS Name,
       COALESCE(c.ApplicationStatus, d.ApprovalStatus, 'n/a') AS Status,
       u.RecoveryCode
FROM Users u
LEFT JOIN Admins a   ON a.UserId = u.Id
LEFT JOIN Doctors d  ON d.UserId = u.Id
LEFT JOIN Patients p ON p.UserId = u.Id
LEFT JOIN Clinics c  ON c.UserId = u.Id
WHERE u.Email LIKE '%@demo.nodaly.ph'
ORDER BY FIELD(u.Role, 'Admin', 'Clinic', 'Doctor', 'Patient'), u.Email;

SELECT Status, COUNT(*) AS Appointments FROM Appointments
WHERE PatientId IN (@pat1, @pat2, @pat3) GROUP BY Status;