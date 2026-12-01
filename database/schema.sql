CREATE DATABASE IF NOT EXISTS clinic_management_db CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
USE clinic_management_db;
CREATE TABLE users (
 user_id INT UNSIGNED AUTO_INCREMENT PRIMARY KEY, username VARCHAR(50) NOT NULL UNIQUE,
 password_hash VARCHAR(255) NOT NULL, role ENUM('Patient','Staff','Doctor','Admin') NOT NULL,
 full_name VARCHAR(150) NOT NULL, status ENUM('Active','Inactive') NOT NULL DEFAULT 'Active',
 must_change_password BOOLEAN NOT NULL DEFAULT FALSE, failed_attempts INT UNSIGNED NOT NULL DEFAULT 0,
 locked_until DATETIME NULL, session_version INT UNSIGNED NOT NULL DEFAULT 0,
 created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
) ENGINE=InnoDB;
CREATE TABLE patients (
 patient_id INT UNSIGNED AUTO_INCREMENT PRIMARY KEY, user_id INT UNSIGNED NULL UNIQUE,
 full_name VARCHAR(150) NOT NULL, birthdate DATE NOT NULL, sex VARCHAR(20) NOT NULL,
 contact_no VARCHAR(30) NOT NULL, address VARCHAR(255) NOT NULL, is_archived BOOLEAN NOT NULL DEFAULT FALSE,
 INDEX ix_patient_name(full_name), FOREIGN KEY(user_id) REFERENCES users(user_id) ON DELETE RESTRICT
) ENGINE=InnoDB;
CREATE TABLE doctors (
 doctor_id INT UNSIGNED AUTO_INCREMENT PRIMARY KEY, user_id INT UNSIGNED NOT NULL UNIQUE,
 full_name VARCHAR(150) NOT NULL, specialization VARCHAR(100) NOT NULL, contact_no VARCHAR(30) NOT NULL,
 status ENUM('Active','Inactive') NOT NULL DEFAULT 'Active', FOREIGN KEY(user_id) REFERENCES users(user_id) ON DELETE RESTRICT
) ENGINE=InnoDB;
CREATE TABLE staff (
 staff_id INT UNSIGNED AUTO_INCREMENT PRIMARY KEY, user_id INT UNSIGNED NOT NULL UNIQUE,
 full_name VARCHAR(150) NOT NULL, position VARCHAR(100) NOT NULL, contact_no VARCHAR(30) NOT NULL,
 FOREIGN KEY(user_id) REFERENCES users(user_id) ON DELETE RESTRICT
) ENGINE=InnoDB;
CREATE TABLE doctor_schedules (
 schedule_id INT UNSIGNED AUTO_INCREMENT PRIMARY KEY, doctor_id INT UNSIGNED NOT NULL,
 day_of_week TINYINT UNSIGNED NOT NULL, start_time TIME NOT NULL, end_time TIME NOT NULL,
 CHECK(day_of_week BETWEEN 1 AND 7), CHECK(start_time < end_time),
 INDEX ix_schedule(doctor_id,day_of_week,start_time), FOREIGN KEY(doctor_id) REFERENCES doctors(doctor_id) ON DELETE RESTRICT
) ENGINE=InnoDB;
CREATE TABLE appointments (
 appointment_id INT UNSIGNED AUTO_INCREMENT PRIMARY KEY, patient_id INT UNSIGNED NOT NULL,
 doctor_id INT UNSIGNED NOT NULL, booked_by INT UNSIGNED NOT NULL, approved_by INT UNSIGNED NULL,
 appointment_date DATE NOT NULL, appointment_time TIME NOT NULL, reason TEXT NOT NULL,
 status ENUM('Pending','Approved','Completed','Cancelled') NOT NULL DEFAULT 'Pending',
 active_slot TINYINT AS (CASE WHEN status IN ('Pending','Approved') THEN 1 ELSE NULL END) STORED,
 created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP, approved_at DATETIME NULL,
 UNIQUE KEY uq_active_slot(doctor_id,appointment_date,appointment_time,active_slot),
 INDEX ix_patient_status(patient_id,status,appointment_date), INDEX ix_doctor_status(doctor_id,status,appointment_date), INDEX ix_status_date(status,appointment_date),
 FOREIGN KEY(patient_id) REFERENCES patients(patient_id) ON DELETE RESTRICT,
 FOREIGN KEY(doctor_id) REFERENCES doctors(doctor_id) ON DELETE RESTRICT,
 FOREIGN KEY(booked_by) REFERENCES users(user_id) ON DELETE RESTRICT,
 FOREIGN KEY(approved_by) REFERENCES staff(staff_id) ON DELETE RESTRICT
) ENGINE=InnoDB;
CREATE TABLE consultation_records (
 consultation_id INT UNSIGNED AUTO_INCREMENT PRIMARY KEY, appointment_id INT UNSIGNED NOT NULL UNIQUE,
 consultation_date DATE NOT NULL, diagnosis TEXT NOT NULL, treatment_notes TEXT NOT NULL,
 updated_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
 FOREIGN KEY(appointment_id) REFERENCES appointments(appointment_id) ON DELETE RESTRICT
) ENGINE=InnoDB;
CREATE TABLE activity_logs (
 log_id BIGINT UNSIGNED AUTO_INCREMENT PRIMARY KEY, user_id INT UNSIGNED NULL,
 action VARCHAR(100) NOT NULL, table_name VARCHAR(64) NULL, record_id BIGINT UNSIGNED NULL,
 action_time DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
 INDEX ix_log_time(action_time), FOREIGN KEY(user_id) REFERENCES users(user_id) ON DELETE RESTRICT
) ENGINE=InnoDB;
CREATE TABLE notifications (
 notification_id BIGINT UNSIGNED AUTO_INCREMENT PRIMARY KEY, user_id INT UNSIGNED NOT NULL,
 appointment_id INT UNSIGNED NOT NULL, message VARCHAR(255) NOT NULL, is_read BOOLEAN NOT NULL DEFAULT FALSE,
 created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
 FOREIGN KEY(user_id) REFERENCES users(user_id) ON DELETE RESTRICT,
 FOREIGN KEY(appointment_id) REFERENCES appointments(appointment_id) ON DELETE RESTRICT,
 INDEX ix_notification(user_id,is_read,created_at)
) ENGINE=InnoDB;
