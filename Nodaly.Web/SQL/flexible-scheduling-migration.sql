-- Apply ONCE after the original nine-table schema (dbsetup.md section 3),
-- BEFORE importing db-finaldata(1).sql. Skip if these columns/table already exist.
USE clinic_db;
ALTER TABLE DoctorSchedules
    MODIFY DayOfWeek ENUM('Monday','Tuesday','Wednesday','Thursday','Friday','Saturday','Sunday') NULL,
    ADD COLUMN SpecificDate DATE NULL,
    ADD COLUMN SlotDurationMinutes INT NOT NULL DEFAULT 30,
    ADD COLUMN EffectiveFrom DATE NULL,
    ADD COLUMN EffectiveUntil DATE NULL,
    ADD COLUMN IsActive TINYINT(1) NOT NULL DEFAULT 1;
CREATE TABLE DoctorScheduleBlocks (
    Id INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
    DoctorId INT NOT NULL,
    BlockDate DATE NOT NULL,
    StartTime TIME NOT NULL,
    EndTime TIME NOT NULL,
    Reason VARCHAR(255) NULL,
    CreatedAt DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    KEY IX_DoctorScheduleBlocks_DoctorId_BlockDate (DoctorId, BlockDate),
    CONSTRAINT CHK_DoctorScheduleBlocks_Time CHECK (StartTime < EndTime),
    CONSTRAINT FK_DoctorScheduleBlocks_Doctors FOREIGN KEY (DoctorId) REFERENCES Doctors(Id) ON DELETE CASCADE
);
