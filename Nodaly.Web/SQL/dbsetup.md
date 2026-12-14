# NODALY CLINIC APPOINTMENT SYSTEM
## Database Setup Guide

Database: `clinic_db`  
DBMS: MySQL 8.0+  
Framework: ASP.NET Core

---

## 1. Prerequisites

Before setting up the database, ensure that the following are installed:

- MySQL Server 8.0 or later
- MySQL Workbench
- Nodaly Clinic Appointment System project
- .NET SDK compatible with the project

## 2. Database Installation

Follow these steps to create the database:

1. Open MySQL Workbench.
2. Connect to your local MySQL Server.
3. Open a new SQL query tab.
4. Copy and execute the database creation scripts in Section 3, skipping the upgrade scripts on a new installation.
5. Execute the test account insertion script in Section 4.
6. Configure the application's database connection string.

---

## 3. Complete Database Setup Script

The following script creates the database, ten tables, primary keys, foreign keys, and indexes.

### 3.1 Create and Select Database

```sql
CREATE DATABASE IF NOT EXISTS clinic_db;

USE clinic_db;
```

### 3.2 Users

Stores login credentials and account information for all system roles. `FailedLoginAttempts` and `LockoutEnd` support the sign-in lockout. `MustChangePassword` is set to 1 when an admin resets a password, and the user must choose a new one at the next sign-in.

```sql
CREATE TABLE Users (
    Id INT NOT NULL AUTO_INCREMENT,
    Email VARCHAR(150) NOT NULL,
    PasswordHash VARCHAR(255) NOT NULL,
    Role ENUM('Admin', 'Clinic', 'Doctor', 'Patient') NOT NULL,
    IsActive TINYINT(1) NOT NULL DEFAULT 1,
    CreatedAt DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    FailedLoginAttempts INT NOT NULL DEFAULT 0,
    LockoutEnd DATETIME(6) NULL,
    MustChangePassword TINYINT(1) NOT NULL DEFAULT 0,
    RecoveryCode VARCHAR(32) NULL,

    PRIMARY KEY (Id),
    UNIQUE KEY UQ_Users_Email (Email)
);
```

**Upgrading an existing database.** If `Users` was created before the `MustChangePassword` column existed, run this once instead of recreating the table:

```sql
ALTER TABLE Users
    ADD COLUMN MustChangePassword TINYINT(1) NOT NULL DEFAULT 0;
```

### 3.3 Admins

Stores administrator profile information.

```sql
CREATE TABLE Admins (
    Id INT NOT NULL AUTO_INCREMENT,
    FullName VARCHAR(100) NOT NULL,
    ContactNumber VARCHAR(20) NULL,
    UserId INT NOT NULL,

    PRIMARY KEY (Id),
    UNIQUE KEY UQ_Admins_UserId (UserId),

    CONSTRAINT FK_Admins_Users
        FOREIGN KEY (UserId)
        REFERENCES Users (Id)
        ON DELETE RESTRICT
);
```

### 3.4 Clinics

Stores clinic information, business permit details, and application approval status.

```sql
CREATE TABLE Clinics (
    Id INT NOT NULL AUTO_INCREMENT,
    ClinicName VARCHAR(150) NOT NULL,
    ContactPerson VARCHAR(100) NOT NULL,
    ContactNumber VARCHAR(20) NOT NULL,
    Address VARCHAR(250) NOT NULL,
    BusinessPermitNumber VARCHAR(50) NOT NULL,
    ApplicationStatus ENUM('Pending', 'Approved', 'Rejected')
        NOT NULL DEFAULT 'Pending',
    DateApplied DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    DateReviewed DATETIME(6) NULL,
    UserId INT NOT NULL,

    PRIMARY KEY (Id),
    UNIQUE KEY UQ_Clinics_UserId (UserId),
    UNIQUE KEY UQ_Clinics_BusinessPermit (BusinessPermitNumber),

    CONSTRAINT FK_Clinics_Users
        FOREIGN KEY (UserId)
        REFERENCES Users (Id)
        ON DELETE RESTRICT
);
```

### 3.5 Doctors

Stores doctor profiles, specialization, license information, and clinic association.

```sql
CREATE TABLE Doctors (
    Id INT NOT NULL AUTO_INCREMENT,
    FullName VARCHAR(100) NOT NULL,
    Specialization VARCHAR(100) NOT NULL,
    LicenseNumber VARCHAR(50) NOT NULL,
    ContactNumber VARCHAR(20) NOT NULL,
    UserId INT NOT NULL,
    ClinicId INT NOT NULL,
    ApprovalStatus ENUM('Pending', 'Approved', 'Rejected')
        NOT NULL DEFAULT 'Pending',

    PRIMARY KEY (Id),
    UNIQUE KEY UQ_Doctors_UserId (UserId),
    UNIQUE KEY UQ_Doctors_LicenseNumber (LicenseNumber),
    KEY IX_Doctors_ClinicId (ClinicId),

    CONSTRAINT FK_Doctors_Users
        FOREIGN KEY (UserId)
        REFERENCES Users (Id)
        ON DELETE RESTRICT,

    CONSTRAINT FK_Doctors_Clinics
        FOREIGN KEY (ClinicId)
        REFERENCES Clinics (Id)
        ON DELETE RESTRICT
);
```

### 3.6 Patients

Stores patient profile and personal information.

```sql
CREATE TABLE Patients (
    Id INT NOT NULL AUTO_INCREMENT,
    FullName VARCHAR(100) NOT NULL,
    Birthdate DATE NOT NULL,
    Sex VARCHAR(10) NOT NULL,
    ContactNumber VARCHAR(20) NOT NULL,
    Address VARCHAR(250) NOT NULL,
    UserId INT NOT NULL,

    PRIMARY KEY (Id),
    UNIQUE KEY UQ_Patients_UserId (UserId),

    CONSTRAINT FK_Patients_Users
        FOREIGN KEY (UserId)
        REFERENCES Users (Id)
        ON DELETE RESTRICT
);
```

### 3.7 Doctor Schedules

Stores doctor availability. A weekly schedule sets `DayOfWeek` and leaves `SpecificDate` empty, and can be limited by `EffectiveFrom` and `EffectiveUntil`. A one-off schedule sets `SpecificDate`, leaves `DayOfWeek` empty, and replaces the weekly schedule on that date. `IsActive` turns a schedule off without deleting it.

```sql
CREATE TABLE DoctorSchedules (
    Id INT NOT NULL AUTO_INCREMENT,
    DoctorId INT NOT NULL,
    DayOfWeek ENUM(
        'Monday', 'Tuesday', 'Wednesday', 'Thursday',
        'Friday', 'Saturday', 'Sunday'
    ) NULL,
    SpecificDate DATE NULL,
    StartTime TIME NOT NULL,
    EndTime TIME NOT NULL,
    SlotDurationMinutes INT NOT NULL DEFAULT 30,
    EffectiveFrom DATE NULL,
    EffectiveUntil DATE NULL,
    IsActive TINYINT(1) NOT NULL DEFAULT 1,

    PRIMARY KEY (Id),
    KEY IX_DoctorSchedules_DoctorId (DoctorId),

    CONSTRAINT CHK_DoctorSchedules_Time
        CHECK (StartTime < EndTime),

    CONSTRAINT FK_DoctorSchedules_Doctors
        FOREIGN KEY (DoctorId)
        REFERENCES Doctors (Id)
        ON DELETE CASCADE
);
```

**Upgrading an existing database.** If `DoctorSchedules` was created without these columns, run this once:

```sql
ALTER TABLE DoctorSchedules
    MODIFY COLUMN DayOfWeek ENUM(
        'Monday', 'Tuesday', 'Wednesday', 'Thursday',
        'Friday', 'Saturday', 'Sunday'
    ) NULL,
    ADD COLUMN SpecificDate DATE NULL,
    ADD COLUMN SlotDurationMinutes INT NOT NULL DEFAULT 30,
    ADD COLUMN EffectiveFrom DATE NULL,
    ADD COLUMN EffectiveUntil DATE NULL,
    ADD COLUMN IsActive TINYINT(1) NOT NULL DEFAULT 1;
```

### 3.7.1 Doctor Schedule Blocks

Stores periods when a doctor cannot take appointments, such as leave or meetings. For an existing database without this table, run only this statement.

```sql
CREATE TABLE DoctorScheduleBlocks (
    Id INT NOT NULL AUTO_INCREMENT,
    DoctorId INT NOT NULL,
    BlockDate DATE NOT NULL,
    StartTime TIME NOT NULL,
    EndTime TIME NOT NULL,
    Reason VARCHAR(255) NULL,
    CreatedAt DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),

    PRIMARY KEY (Id),
    KEY IX_DoctorScheduleBlocks_DoctorDate (DoctorId, BlockDate),

    CONSTRAINT CHK_DoctorScheduleBlocks_Time
        CHECK (StartTime < EndTime),

    CONSTRAINT FK_DoctorScheduleBlocks_Doctors
        FOREIGN KEY (DoctorId)
        REFERENCES Doctors (Id)
        ON DELETE CASCADE
);
```

### 3.8 Appointments

Stores appointment requests, schedules, and approval information.

```sql
CREATE TABLE Appointments (
    Id INT NOT NULL AUTO_INCREMENT,
    PatientId INT NOT NULL,
    DoctorId INT NOT NULL,
    AppointmentDate DATE NOT NULL,
    AppointmentTime TIME NOT NULL,
    Reason VARCHAR(500) NOT NULL,
    Status ENUM('Pending', 'Approved', 'Completed', 'Cancelled')
        NOT NULL DEFAULT 'Pending',
    ApprovedByClinicId INT NULL,
    CreatedAt DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),

    PRIMARY KEY (Id),
    KEY IX_Appointments_DoctorSlot
        (DoctorId, AppointmentDate, AppointmentTime),
    KEY IX_Appointments_PatientId (PatientId),
    KEY IX_Appointments_Status (Status),

    CONSTRAINT FK_Appointments_Patients
        FOREIGN KEY (PatientId)
        REFERENCES Patients (Id)
        ON DELETE RESTRICT,

    CONSTRAINT FK_Appointments_Doctors
        FOREIGN KEY (DoctorId)
        REFERENCES Doctors (Id)
        ON DELETE RESTRICT,

    CONSTRAINT FK_Appointments_Clinics
        FOREIGN KEY (ApprovedByClinicId)
        REFERENCES Clinics (Id)
        ON DELETE SET NULL
);
```

### 3.9 Consultation Records

Stores medical consultation information associated with appointments.

```sql
CREATE TABLE ConsultationRecords (
    Id INT NOT NULL AUTO_INCREMENT,
    AppointmentId INT NOT NULL,
    ConsultationDate DATE NOT NULL,
    Diagnosis TEXT NOT NULL,
    TreatmentNotes TEXT NOT NULL,
    CreatedAt DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),

    PRIMARY KEY (Id),
    UNIQUE KEY UQ_ConsultationRecords_AppointmentId (AppointmentId),

    CONSTRAINT FK_ConsultationRecords_Appointments
        FOREIGN KEY (AppointmentId)
        REFERENCES Appointments (Id)
        ON DELETE RESTRICT
);
```

### 3.10 Activity Logs

Records user activities and system operations for auditing purposes.

```sql
CREATE TABLE ActivityLogs (
    Id INT NOT NULL AUTO_INCREMENT,
    UserId INT NULL,
    Action VARCHAR(255) NOT NULL,
    TableName VARCHAR(50) NULL,
    RecordId INT NULL,
    ActionTime DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),

    PRIMARY KEY (Id),
    KEY IX_ActivityLogs_ActionTime (ActionTime),
    KEY IX_ActivityLogs_UserId (UserId),

    CONSTRAINT FK_ActivityLogs_Users
        FOREIGN KEY (UserId)
        REFERENCES Users (Id)
        ON DELETE SET NULL
);
```

### 3.11 Verify Database Tables

```sql
USE clinic_db;

SHOW TABLES;
```

The database contains the following ten tables:

1. Users
2. Admins
3. Clinics
4. Doctors
5. Patients
6. DoctorSchedules
7. DoctorScheduleBlocks
8. Appointments
9. ConsultationRecords
10. ActivityLogs

---

## 4. Development Test Accounts

This section provides sample accounts for testing the different system roles and approval workflows.

Default password for all test accounts: `Pass1234`

The password hashes use the ASP.NET Core Identity V3 format with 100,000 PBKDF2-HMAC-SHA512 iterations and individually generated salts.

### 4.1 Test Account Insertion Script

Execute this complete script after creating all ten database tables.

```sql
USE clinic_db;

-- ============================================================
-- 12. TEST ACCOUNTS
-- Default password for all accounts: Pass1234
-- ASP.NET Core Identity V3 password hashes
-- Intended for fresh development/test database installations
-- ============================================================

-- 12.1 Create user accounts

INSERT INTO Users
    (Email, PasswordHash, Role, IsActive)
VALUES
(
    'patient1@test.com',
    'AQAAAAIAAYagAAAAEJ4KpfoxeCc3dVTTcT/+dVkIyk0MEqhy7rCrQJzYM/82q1dV6V9ZYNNH0Xa4i/DcWg==',
    'Patient', 1
),
(
    'doctor1@test.com',
    'AQAAAAIAAYagAAAAEOMWhpTIDq2rvxQkIozdIW/ej/OOgmm7oZ0fS589SOlsQxZ8XI6zWF9mKufUKC2Xww==',
    'Doctor', 1
),
(
    'clinic1@test.com',
    'AQAAAAIAAYagAAAAEL3GslusBpfYqukOBPoYdrVjpgDm9gOmReciAfVbvYgDdgtZQRti43JpIFqQJ2Z+2A==',
    'Clinic', 1
),
(
    'clinic2@test.com',
    'AQAAAAIAAYagAAAAEOLhssGD3SimQiUz+C93OcjtO1Vd7MN8Qd6F5gxsPA0TV+9aI2CR+yIqTSKVLF81wA==',
    'Clinic', 1
),
(
    'clinic3@test.com',
    'AQAAAAIAAYagAAAAEFVlUmUyfKLdQkFoYSwr1yujcidhnyd9c1AwrkdmfVNZsN1RsrkznteYdj111G84dQ==',
    'Clinic', 1
),
(
    'admin1@test.com',
    'AQAAAAIAAYagAAAAEBcPrneXzhKahC+SlG5597cZoVUs9WGkY1UDcAwdU9vRzY3JbPIg56+1TtnM6nxVAA==',
    'Admin', 1
),
(
    'inactive1@test.com',
    'AQAAAAIAAYagAAAAEHSefwsX18MPvMmZVo4bEXBlt6yTX9sNHXQdJN0pAVod+GiJYGWCdbRJcd7JMoLngQ==',
    'Patient', 0
);

-- ============================================================
-- 12.2 Create clinic profiles
-- ============================================================

INSERT INTO Clinics
    (ClinicName, ContactPerson, ContactNumber, Address,
     BusinessPermitNumber, ApplicationStatus, UserId)
SELECT
    'Nodaly Approved Clinic',
    'Test Clinic Manager',
    '09171234567',
    'Cebu City, Cebu',
    'TEST-PERMIT-001',
    'Approved',
    Id
FROM Users
WHERE Email = 'clinic1@test.com';

INSERT INTO Clinics
    (ClinicName, ContactPerson, ContactNumber, Address,
     BusinessPermitNumber, ApplicationStatus, UserId)
SELECT
    'Nodaly Pending Clinic',
    'Pending Clinic Manager',
    '09181234567',
    'Mandaue City, Cebu',
    'TEST-PERMIT-002',
    'Pending',
    Id
FROM Users
WHERE Email = 'clinic2@test.com';

INSERT INTO Clinics
    (ClinicName, ContactPerson, ContactNumber, Address,
     BusinessPermitNumber, ApplicationStatus, UserId)
SELECT
    'Nodaly Rejected Clinic',
    'Rejected Clinic Manager',
    '09191234567',
    'Lapu-Lapu City, Cebu',
    'TEST-PERMIT-003',
    'Rejected',
    Id
FROM Users
WHERE Email = 'clinic3@test.com';

-- ============================================================
-- 12.3 Create doctor profile
-- Doctor is associated with the approved clinic
-- ============================================================

INSERT INTO Doctors
    (FullName, Specialization, LicenseNumber,
     ContactNumber, UserId, ClinicId, ApprovalStatus)
SELECT
    'Dr. Test Account',
    'General Medicine',
    'TEST-LICENSE-001',
    '09201234567',
    u.Id,
    c.Id,
    'Approved'
FROM Users u
CROSS JOIN Clinics c
WHERE u.Email = 'doctor1@test.com'
  AND c.BusinessPermitNumber = 'TEST-PERMIT-001';

-- ============================================================
-- 12.4 Create patient profiles
-- ============================================================

INSERT INTO Patients
    (FullName, Birthdate, Sex, ContactNumber, Address, UserId)
SELECT
    'Test Patient',
    '2000-01-15',
    'Male',
    '09211234567',
    'Cebu City, Cebu',
    Id
FROM Users
WHERE Email = 'patient1@test.com';

-- Deactivated patient account

INSERT INTO Patients
    (FullName, Birthdate, Sex, ContactNumber, Address, UserId)
SELECT
    'Inactive Test Patient',
    '2000-06-20',
    'Female',
    '09221234567',
    'Mandaue City, Cebu',
    Id
FROM Users
WHERE Email = 'inactive1@test.com';

-- ============================================================
-- 12.5 Create administrator profile
-- ============================================================

INSERT INTO Admins
    (FullName, ContactNumber, UserId)
SELECT
    'System Administrator',
    '09231234567',
    Id
FROM Users
WHERE Email = 'admin1@test.com';

-- ============================================================
-- 13. VERIFY TEST ACCOUNTS
-- ============================================================

SELECT
    u.Id,
    u.Email,
    u.Role,
    u.IsActive,
    CASE
        WHEN u.Role = 'Clinic' THEN c.ApplicationStatus
        WHEN u.Role = 'Doctor' THEN d.ApprovalStatus
        ELSE 'N/A'
    END AS ApprovalStatus
FROM Users u
LEFT JOIN Clinics c ON c.UserId = u.Id
LEFT JOIN Doctors d ON d.UserId = u.Id
WHERE u.Email LIKE '%@test.com'
ORDER BY u.Id;

-- ============================================================
-- END OF TEST ACCOUNT SETUP
-- ============================================================
```

### 4.2 Test Account Reference

All accounts use the same test password: `Pass1234`.

| Email | Password | Role | Status |
|---|---|---|---|
| patient1@test.com | `Pass1234` | Patient | Active |
| doctor1@test.com | `Pass1234` | Doctor | Approved |
| clinic1@test.com | `Pass1234` | Clinic | Approved |
| clinic2@test.com | `Pass1234` | Clinic | Pending |
| clinic3@test.com | `Pass1234` | Clinic | Rejected |
| admin1@test.com | `Pass1234` | Admin | Active |
| inactive1@test.com | `Pass1234` | Patient | Deactivated |

### 4.3 Test Account Notes

- The inactive account is assigned the Patient role.
- The doctor is associated with the approved clinic.
- The three clinic accounts have distinct application statuses.
- The doctor has an approved doctor profile.
- All test accounts have corresponding role-specific records.
- All identities, license numbers, business permits, and contact details are fictional sample data.

The supplied password hashes should be tested against the application's actual `PasswordHasher<User>` implementation. They are intended to use the standard ASP.NET Core Identity V3 configuration.

---

## 5. Application Connection Configuration

After executing the SQL scripts, configure the application's database connection.

Open the project's `appsettings.json` file.

Locate the `DefaultConnection` connection string and replace the username and password with the credentials configured in your local MySQL installation.

### Example Configuration

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Port=3306;Database=clinic_db;User ID=YOUR_LOCAL_USERNAME;Password=YOUR_LOCAL_PASSWORD;"
  }
}
```

### Configuration Reference

| Property | Description |
|---|---|
| Server | MySQL server address. Use `localhost` for a local installation. |
| Port | MySQL port. Usually `3306`. |
| Database | Database name: `clinic_db`. |
| User ID | Your local MySQL username. |
| Password | Your local MySQL password. |

Your MySQL username and password are the credentials configured in your MySQL Server, not necessarily your Windows account credentials.

---

## 6. Security Notes

1. The database creation and test account scripts are intended for fresh development database installations.
2. The table creation and test account insertion statements are not idempotent. Executing them again against an existing database may produce errors due to existing tables or duplicate records.
3. The provided test accounts are intended exclusively for local development and testing. Do not use them in production.
4. Verify password hash compatibility with the application's password hashing configuration.
5. Never expose actual database credentials in public Git repositories.
6. The database uses foreign-key constraints to maintain relationships between users, clinics, doctors, patients, appointments, and consultation records.
7. For local development, ASP.NET Core User Secrets is recommended for storing database credentials outside `appsettings.json`.

---

END OF DATABASE SETUP GUIDE

Nodaly Clinic Appointment System — Database Documentation
### Existing database: recovery code compatibility
If `SHOW COLUMNS FROM Users LIKE 'RecoveryCode';` returns no rows, run once: `ALTER TABLE Users ADD COLUMN RecoveryCode VARCHAR(32) NULL;` on the intended database. Fresh schemas above already include the column.
