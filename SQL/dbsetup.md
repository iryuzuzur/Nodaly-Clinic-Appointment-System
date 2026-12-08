NODALY CLINIC APPOINTMENT SYSTEM
DATABASE SETUP SCRIPT

Database: clinic_db
DBMS: MySQL 8.0+

INSTRUCTIONS
1. Open MySQL Workbench.
2. Open a new SQL query tab.
3. Copy and execute the entire SQL script.
4. Verify that the clinic_db database and all tables have been created.
5. Configure the application's database connection string in appsettings.json using your local MySQL credentials.
-- ============================================================
-- NODALY CLINIC APPOINTMENT SYSTEM
-- DATABASE SETUP SCRIPT
-- ============================================================

-- 1. CREATE AND SELECT DATABASE

CREATE DATABASE IF NOT EXISTS clinic_db;

USE clinic_db;


-- ============================================================
-- 2. USERS
-- Login accounts for all system roles
-- ============================================================

CREATE TABLE Users (
    Id INT NOT NULL AUTO_INCREMENT,
    Email VARCHAR(150) NOT NULL,
    PasswordHash VARCHAR(255) NOT NULL,
    Role ENUM('Admin', 'Clinic', 'Doctor', 'Patient') NOT NULL,
    IsActive TINYINT(1) NOT NULL DEFAULT 1,
    FailedLoginAttempts INT NOT NULL DEFAULT 0,
    LockoutEnd DATETIME(6) NULL,
    CreatedAt DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),

    PRIMARY KEY (Id),
    UNIQUE KEY UQ_Users_Email (Email)
);


-- ============================================================
-- 3. ADMINS
-- ============================================================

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


-- ============================================================
-- 4. CLINICS
-- ============================================================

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


-- ============================================================
-- 5. DOCTORS
-- ============================================================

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


-- ============================================================
-- 6. PATIENTS
-- ============================================================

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


-- ============================================================
-- 7. DOCTOR SCHEDULES
-- ============================================================

CREATE TABLE DoctorSchedules (
    Id INT NOT NULL AUTO_INCREMENT,
    DoctorId INT NOT NULL,
    DayOfWeek ENUM(
        'Monday', 'Tuesday', 'Wednesday', 'Thursday',
        'Friday', 'Saturday', 'Sunday'
    ) NOT NULL,
    StartTime TIME NOT NULL,
    EndTime TIME NOT NULL,

    PRIMARY KEY (Id),
    KEY IX_DoctorSchedules_DoctorId (DoctorId),

    CONSTRAINT CHK_DoctorSchedules_Time
        CHECK (StartTime < EndTime),

    CONSTRAINT FK_DoctorSchedules_Doctors
        FOREIGN KEY (DoctorId)
        REFERENCES Doctors (Id)
        ON DELETE CASCADE
);


-- ============================================================
-- 8. APPOINTMENTS
-- ============================================================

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


-- ============================================================
-- 9. CONSULTATION RECORDS
-- ============================================================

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


-- ============================================================
-- 10. ACTIVITY LOGS
-- ============================================================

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


-- ============================================================
-- 11. VERIFY DATABASE TABLES
-- ============================================================

SHOW TABLES;

-- END OF DATABASE SETUP


APPSETTINGS.JSON CONFIGURATION

After executing the SQL script, open the appsettings.json file in the project.

Locate the DefaultConnection connection string and replace the username and password with the credentials configured in your local MySQL installation.

Example:
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Port=3306;Database=clinic_db;User ID=YOUR_LOCAL_USERNAME;Password=YOUR_LOCAL_PASSWORD;"
  }
}


Replace the following values:
- Server: localhost, if MySQL is running locally.
- Port: 3306, unless your MySQL installation uses another port.
- Database: clinic_db.
- User ID: Your local MySQL username.
- Password: Your local MySQL password.
IMPORTANT: The MySQL username and password are the credentials configured in your local MySQL Server, not necessarily your Windows account credentials.

DATABASE SETUP CHECKLIST
1. MySQL Server is installed and running.
2. clinic_db has been created.
3. All 10 tables have been successfully created.
4. Foreign-key relationships have been created.
5. DefaultConnection in appsettings.json has been updated.
6. The application can successfully connect to the database.
7. The application starts without database connection errors.
SECURITY NOTE

Do not commit actual database passwords to a public Git repository. For local development, ASP.NET Core User Secrets is recommended for storing credentials outside appsettings.json.