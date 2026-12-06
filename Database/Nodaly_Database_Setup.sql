CREATE DATABASE IF NOT EXISTS clinic_db;
USE clinic_db;

-- Remove old tables and previous attempts
SET FOREIGN_KEY_CHECKS = 0;

DROP TABLE IF EXISTS ConsultationRecords;
DROP TABLE IF EXISTS consultation_records;

DROP TABLE IF EXISTS Appointments;
DROP TABLE IF EXISTS appointments;

DROP TABLE IF EXISTS DoctorSchedules;
DROP TABLE IF EXISTS doctor_schedules;

DROP TABLE IF EXISTS staff;

DROP TABLE IF EXISTS Patients;
DROP TABLE IF EXISTS patients;

DROP TABLE IF EXISTS Doctors;
DROP TABLE IF EXISTS doctors;

DROP TABLE IF EXISTS Clinics;
DROP TABLE IF EXISTS Admins;

DROP TABLE IF EXISTS Users;
DROP TABLE IF EXISTS users;

SET FOREIGN_KEY_CHECKS = 1;

SET FOREIGN_KEY_CHECKS = 0;
DROP TABLE IF EXISTS consultation_records;
DROP TABLE IF EXISTS appointments;
DROP TABLE IF EXISTS doctor_schedules;
DROP TABLE IF EXISTS staff;
DROP TABLE IF EXISTS Patients;
DROP TABLE IF EXISTS Doctors;
DROP TABLE IF EXISTS Clinics;
DROP TABLE IF EXISTS Admins;
DROP TABLE IF EXISTS Users;
DROP TABLE IF EXISTS patients;
DROP TABLE IF EXISTS doctors;
DROP TABLE IF EXISTS users;
SET FOREIGN_KEY_CHECKS = 1;

-- 1. Users (login account for every role)
CREATE TABLE Users (
Id INT NOT NULL AUTO_INCREMENT,
Email VARCHAR(150) NOT NULL,
PasswordHash VARCHAR(255) NOT NULL,
Role ENUM('Admin', 'Clinic', 'Doctor', 'Patient') NOT NULL,
IsActive TINYINT(1) NOT NULL DEFAULT 1,
CreatedAt DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
PRIMARY KEY (Id),
UNIQUE KEY UQ_Users_Email (Email)
);

-- 2. Admins
CREATE TABLE Admins (
Id INT NOT NULL AUTO_INCREMENT,
FullName VARCHAR(100) NOT NULL,
ContactNumber VARCHAR(20) NULL,
UserId INT NOT NULL,
PRIMARY KEY (Id),
UNIQUE KEY UQ_Admins_UserId (UserId),
CONSTRAINT FK_Admins_Users FOREIGN KEY (UserId)
REFERENCES Users (Id) ON DELETE RESTRICT
);

-- 3. Clinics (needs admin approval)
CREATE TABLE Clinics (
Id INT NOT NULL AUTO_INCREMENT,
ClinicName VARCHAR(150) NOT NULL,
ContactPerson VARCHAR(100) NOT NULL,
ContactNumber VARCHAR(20) NOT NULL,
Address VARCHAR(250) NOT NULL,
BusinessPermitNumber VARCHAR(50) NOT NULL,
ApplicationStatus ENUM('Pending', 'Approved', 'Rejected') NOT NULL DEFAULT 'Pending',
DateApplied DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
DateReviewed DATETIME(6) NULL,
UserId INT NOT NULL,
PRIMARY KEY (Id),
UNIQUE KEY UQ_Clinics_UserId (UserId),
UNIQUE KEY UQ_Clinics_BusinessPermit (BusinessPermitNumber),
CONSTRAINT FK_Clinics_Users FOREIGN KEY (UserId)
REFERENCES Users (Id) ON DELETE RESTRICT
);

-- 4. Doctors (belong to a clinic)
CREATE TABLE Doctors (
Id INT NOT NULL AUTO_INCREMENT,
FullName VARCHAR(100) NOT NULL,
Specialization VARCHAR(100) NOT NULL,
LicenseNumber VARCHAR(50) NOT NULL,
ContactNumber VARCHAR(20) NOT NULL,
UserId INT NOT NULL,
ClinicId INT NOT NULL,
PRIMARY KEY (Id),
UNIQUE KEY UQ_Doctors_UserId (UserId),
UNIQUE KEY UQ_Doctors_LicenseNumber (LicenseNumber),
KEY IX_Doctors_ClinicId (ClinicId),
CONSTRAINT FK_Doctors_Users FOREIGN KEY (UserId)
REFERENCES Users (Id) ON DELETE RESTRICT,
CONSTRAINT FK_Doctors_Clinics FOREIGN KEY (ClinicId)
REFERENCES Clinics (Id) ON DELETE RESTRICT
);

-- 5. Patients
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
CONSTRAINT FK_Patients_Users FOREIGN KEY (UserId)
REFERENCES Users (Id) ON DELETE RESTRICT
);

-- Weekly availability per doctor
CREATE TABLE DoctorSchedules (
Id INT NOT NULL AUTO_INCREMENT,
    DoctorId INT NOT NULL,
    DayOfWeek ENUM('Monday','Tuesday','Wednesday','Thursday','Friday','Saturday','Sunday') NOT NULL,
    StartTime TIME NOT NULL,
    EndTime TIME NOT NULL,
    PRIMARY KEY (Id),
    KEY IX_DoctorSchedules_DoctorId (DoctorId),
    CONSTRAINT CHK_DoctorSchedules_Time CHECK (StartTime < EndTime),
    CONSTRAINT FK_DoctorSchedules_Doctors FOREIGN KEY (DoctorId)
        REFERENCES Doctors (Id) ON DELETE CASCADE
);

-- Appointment requests
CREATE TABLE Appointments (
    Id INT NOT NULL AUTO_INCREMENT,
    PatientId INT NOT NULL,
    DoctorId INT NOT NULL,
    AppointmentDate DATE NOT NULL,
    AppointmentTime TIME NOT NULL,
    Reason VARCHAR(500) NOT NULL,
    Status ENUM('Pending','Approved','Completed','Cancelled') NOT NULL DEFAULT 'Pending',
    ApprovedByClinicId INT NULL,
    CreatedAt DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    PRIMARY KEY (Id),
    KEY IX_Appointments_DoctorSlot (DoctorId, AppointmentDate, AppointmentTime),
    KEY IX_Appointments_PatientId (PatientId),
    KEY IX_Appointments_Status (Status),
    CONSTRAINT FK_Appointments_Patients FOREIGN KEY (PatientId)
        REFERENCES Patients (Id) ON DELETE RESTRICT,
    CONSTRAINT FK_Appointments_Doctors FOREIGN KEY (DoctorId)
        REFERENCES Doctors (Id) ON DELETE RESTRICT,
    CONSTRAINT FK_Appointments_Clinics FOREIGN KEY (ApprovedByClinicId)
        REFERENCES Clinics (Id) ON DELETE SET NULL
);

-- Private clinical notes (one per appointment)
CREATE TABLE ConsultationRecords (
    Id INT NOT NULL AUTO_INCREMENT,
    AppointmentId INT NOT NULL,
    ConsultationDate DATE NOT NULL,
    Diagnosis TEXT NOT NULL,
    TreatmentNotes TEXT NOT NULL,
    CreatedAt DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    PRIMARY KEY (Id),
    UNIQUE KEY UQ_ConsultationRecords_AppointmentId (AppointmentId),
    CONSTRAINT FK_ConsultationRecords_Appointments FOREIGN KEY (AppointmentId)
        REFERENCES Appointments (Id) ON DELETE RESTRICT
);