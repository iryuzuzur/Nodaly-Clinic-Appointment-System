CREATE DATABASE IF NOT EXISTS clinic_db;

USE clinic_db;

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
