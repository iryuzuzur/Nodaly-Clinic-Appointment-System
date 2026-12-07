-- =====================================================================
-- PROPOSED CHANGES to the original schema (dbsetup.txt is NOT modified).
-- Run this ONCE, against the same database, before starting the app.
-- Needed for: sign-in lockout, clinic approval of doctors, activity log.
-- =====================================================================

-- 1. Lockout after repeated wrong passwords (Users)
ALTER TABLE Users
    ADD COLUMN FailedLoginAttempts INT NOT NULL DEFAULT 0,
    ADD COLUMN LockoutEnd DATETIME(6) NULL;

-- 2. A doctor must be accepted by the clinic they registered under (Doctors)
ALTER TABLE Doctors
    ADD COLUMN ApprovalStatus ENUM('Pending','Approved','Rejected') NOT NULL DEFAULT 'Pending';

-- Doctors that already exist keep working: mark them Approved (run once, now).
UPDATE Doctors SET ApprovalStatus = 'Approved';

-- 3. Activity log (SRS ADM-6): who did what, and when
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
    CONSTRAINT FK_ActivityLogs_Users FOREIGN KEY (UserId)
        REFERENCES Users (Id) ON DELETE SET NULL
);
