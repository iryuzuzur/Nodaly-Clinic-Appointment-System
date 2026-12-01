-- Change both passwords before running as a local database administrator.
CREATE USER 'clinic_app'@'127.0.0.1' IDENTIFIED BY 'CHANGE_APP_PASSWORD';
GRANT SELECT, INSERT, UPDATE ON clinic_management_db.* TO 'clinic_app'@'127.0.0.1';
GRANT DELETE ON clinic_management_db.patients TO 'clinic_app'@'127.0.0.1';
-- Separate local-only maintenance identity. Keep its credentials private.
CREATE USER 'clinic_backup'@'127.0.0.1' IDENTIFIED BY 'CHANGE_BACKUP_PASSWORD';
GRANT ALL PRIVILEGES ON clinic_management_db.* TO 'clinic_backup'@'127.0.0.1';
