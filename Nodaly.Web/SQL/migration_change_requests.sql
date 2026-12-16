-- Nodaly: non-destructive upgrade for an EXISTING clinic_db.
-- Back up first. Safe to run more than once. No table or row is dropped.
USE clinic_db;

-- Doctor affiliation: adds 'Removed' (existing values are kept)
ALTER TABLE Doctors
    MODIFY COLUMN ApprovalStatus ENUM('Pending', 'Approved', 'Rejected', 'Removed')
        NOT NULL DEFAULT 'Pending';

CREATE TABLE IF NOT EXISTS AppointmentRequests (
    Id INT NOT NULL AUTO_INCREMENT,
    AppointmentId INT NOT NULL,
    Type ENUM('Reschedule', 'Cancellation') NOT NULL,
    Status ENUM('Pending', 'Approved', 'Rejected') NOT NULL DEFAULT 'Pending',
    Reason VARCHAR(500) NOT NULL,
    OriginalDate DATE NOT NULL,
    OriginalTime TIME NOT NULL,
    ProposedDate DATE NULL,
    ProposedTime TIME NULL,
    RequestedByUserId INT NOT NULL,
    CreatedAt DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    ReviewedByUserId INT NULL,
    ReviewedAt DATETIME(6) NULL,
    ReviewNote VARCHAR(255) NULL,
    -- Filled only while pending, so the unique key allows one open request per appointment
    PendingAppointmentId INT GENERATED ALWAYS AS (IF(Status = 'Pending', AppointmentId, NULL)) STORED,

    PRIMARY KEY (Id),
    UNIQUE KEY UQ_AppointmentRequests_Pending (PendingAppointmentId),
    KEY IX_AppointmentRequests_Appointment (AppointmentId),
    KEY IX_AppointmentRequests_Status (Status),

    CONSTRAINT CHK_AppointmentRequests_Slot
        CHECK (Type <> 'Reschedule' OR (ProposedDate IS NOT NULL AND ProposedTime IS NOT NULL)),
    CONSTRAINT FK_AppointmentRequests_Appointments
        FOREIGN KEY (AppointmentId) REFERENCES Appointments (Id) ON DELETE RESTRICT,
    CONSTRAINT FK_AppointmentRequests_Requester
        FOREIGN KEY (RequestedByUserId) REFERENCES Users (Id) ON DELETE RESTRICT,
    CONSTRAINT FK_AppointmentRequests_Reviewer
        FOREIGN KEY (ReviewedByUserId) REFERENCES Users (Id) ON DELETE SET NULL
);

CREATE TABLE IF NOT EXISTS EmailChangeRequests (
    Id INT NOT NULL AUTO_INCREMENT,
    UserId INT NOT NULL,
    OldEmail VARCHAR(150) NOT NULL,
    NewEmail VARCHAR(150) NOT NULL,
    Status ENUM('Pending', 'Approved', 'Rejected') NOT NULL DEFAULT 'Pending',
    ClinicId INT NULL,
    ClinicStatus ENUM('Pending', 'Approved', 'Rejected') NULL,
    ClinicReviewedByUserId INT NULL,
    ClinicReviewedAt DATETIME(6) NULL,
    AdminReviewedByUserId INT NULL,
    AdminReviewedAt DATETIME(6) NULL,
    CreatedAt DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    PendingUserId INT GENERATED ALWAYS AS (IF(Status = 'Pending', UserId, NULL)) STORED,

    PRIMARY KEY (Id),
    UNIQUE KEY UQ_EmailChangeRequests_Pending (PendingUserId),
    KEY IX_EmailChangeRequests_User (UserId),
    KEY IX_EmailChangeRequests_Clinic (ClinicId, Status),

    CONSTRAINT FK_EmailChangeRequests_Users
        FOREIGN KEY (UserId) REFERENCES Users (Id) ON DELETE RESTRICT,
    CONSTRAINT FK_EmailChangeRequests_Clinics
        FOREIGN KEY (ClinicId) REFERENCES Clinics (Id) ON DELETE RESTRICT,
    CONSTRAINT FK_EmailChangeRequests_ClinicReviewer
        FOREIGN KEY (ClinicReviewedByUserId) REFERENCES Users (Id) ON DELETE SET NULL,
    CONSTRAINT FK_EmailChangeRequests_AdminReviewer
        FOREIGN KEY (AdminReviewedByUserId) REFERENCES Users (Id) ON DELETE SET NULL
);

CREATE TABLE IF NOT EXISTS Notifications (
    Id INT NOT NULL AUTO_INCREMENT,
    UserId INT NOT NULL,
    Message VARCHAR(255) NOT NULL,
    Page VARCHAR(50) NULL,
    AppointmentId INT NULL,
    CreatedAt DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),

    PRIMARY KEY (Id),
    KEY IX_Notifications_UserTime (UserId, CreatedAt),

    CONSTRAINT FK_Notifications_Users
        FOREIGN KEY (UserId) REFERENCES Users (Id) ON DELETE CASCADE,
    CONSTRAINT FK_Notifications_Appointments
        FOREIGN KEY (AppointmentId) REFERENCES Appointments (Id) ON DELETE CASCADE
);

-- Users.MustChangePassword is no longer used by the application. It has a default of 0,
-- so it can safely stay. Removing it is optional:
-- ALTER TABLE Users DROP COLUMN MustChangePassword;
