# Clinic Appointment and Patient Management System

Local PHP REST API for the November 2026 University of Cebu – Banilad SRS. PHP 8.1+ (8.2+ recommended), PDO MySQL, Apache and MariaDB/MySQL with stored generated columns and InnoDB. No Composer or Node.js required. Academic development build, not certified for real patient data.

## Install on Windows / XAMPP

1. Extract this folder to `C:\xampp\htdocs\clinic-management`. In XAMPP Control Panel start Apache and MySQL. Verify `http://localhost/` and `http://localhost/phpmyadmin/`.
2. Stop Apache while installing. Open `C:\xampp\apache\conf\httpd.conf` in an editor as needed. Verify `LoadModule alias_module`, `LoadModule rewrite_module` and PHP integration are enabled. Append the configuration below. This denies the project source directory and allows only public/. The slash at the end of Alias matters. Restart Apache after configuration and bootstrap are finished.

````apache
Alias "/clinic-management" "C:/xampp/htdocs/clinic-management/public"

<Directory "C:/xampp/htdocs/clinic-management">
    AllowOverride None
    Require all denied
</Directory>

<Directory "C:/xampp/htdocs/clinic-management/public">
    Options -Indexes +FollowSymLinks
    AllowOverride All
    Require local
    DirectoryIndex index.php
</Directory>

<Directory "C:/xampp/clinic-private">
    Require all denied
</Directory>

3. In phpMyAdmin (MySQL must be running; if Apache is stopped use XAMPP MySQL CLI instead or temporarily restart Apache with the above config), use **Import** and select `database/schema.sql`. Run once against a new database; it deliberately does not drop existing tables. Verify nine tables in `clinic_management_db`. If schema import fails, inspect the error and do not continue with a partial import.
4. Edit a local copy of `database/permissions.example.sql` with two different strong passwords (use letters/numbers to simplify SQL quoting). Import the edited copy as a database administrator. The app account has CRUD only where needed; maintenance credentials are separate. Never use database root as the API user. Delete the edited SQL copy after successful setup. If users already exist, adjust using ALTER USER instead of rerunning CREATE USER.
5. Copy `config/config.example.php` to `config/config.php`. Set the application database password, port and paths. Leave `secure_cookie=false` only on local HTTP. Create `C:\xampp\clinic-private\backups` and restrict this directory's Windows permissions to the OS operator and the account running Apache. Copy `config/backup.example.cnf` to `C:\xampp\clinic-private\backup.cnf` and set the maintenance password/port. Protect the file with OS permissions. Never place real backups in htdocs. Ensure Apache can create the maintenance.lock file. The config PHP is in a denied source directory, not public/.
6. Open Command Prompt (cmd.exe), run:

```bat
cd /d C:\xampp\htdocs\clinic-management
C:\xampp\php\php.exe -m
C:\xampp\php\php.exe scripts\bootstrap-admin.php
````

`pdo_mysql` must be listed. The bootstrap asks for a name and username and prints a random temporary password once; copy it privately. It requires an empty users table. Do not make the API available before bootstrap. If readline is unavailable, use the XAMPP Shell and ensure the PHP readline extension is enabled. If admin bootstrap fails, inspect the configuration/DB access; do not manually insert plaintext passwords. 7. Start/restart Apache. Open `http://localhost/clinic-management/api/health`. Expected: `{"success":true,"data":{"server":"online","database":"connected"}}`. A browser visiting `/clinic-management/` also gets the health JSON, not a frontend. If rewrite is unavailable, use `/clinic-management/index.php?route=health` and analogous route parameters. Verify `/clinic-management/config/config.php`, `/clinic-management/app/core.php`, `/clinic-management/database/schema.sql` cannot return source or sensitive information. Apache is intentionally local-only. 8. Import `tests/clinic-api.postman_collection.json` into Postman. Login with your bootstrap admin, change the temporary password, then login again. Requests require cookie persistence and a CSRF header on authenticated mutations. See `docs/API.md` for every route and `docs/TESTING.md` for the scenario sequence. All sample names/data must be fictional. No real patient records until reviewed and tested. 9. For sample users, create a Doctor and Staff through the Admin POST /users route, then each logs in and changes their temporary password. Register a Patient through POST /auth/register. Staff/Admin sets a doctor schedule before booking. The collection contains example bodies and uses variables for IDs, dates, tokens and credentials. 10. Daily backup: Windows Task Scheduler → Create Basic Task → Daily → choose time when MySQL is running → Start a program: `C:\xampp\php\php.exe` → Add arguments: `"C:\xampp\htdocs\clinic-management\scripts\daily-backup.php"` → Start in: `C:\xampp\htdocs\clinic-management`. Use an OS account with access to private backup directory; test Run manually. Backup retention/off-site encrypted copies are the operator's responsibility. Verify restore on a disposable local database, not the live academic dataset.

## Troubleshooting

- Apache port conflict: check XAMPP log and `netstat -ano | findstr :80`; if Apache uses 8080, change all URLs and the frontend base URL to `http://localhost:8080/clinic-management/`.
- MySQL stopped or port conflict: inspect mysql_error.log; use the actual MySQL port in both configs; never delete database files to fix a startup error.
- 404 for API: verify Alias, mod_rewrite, AllowOverride and project directory; try index.php?route=health. Apache config syntax: `C:\xampp\apache\bin\httpd.exe -t`.
- 500: check Apache error.log and whether config/config.php exists, PDO MySQL enabled, DB credentials correct and private directory writable. Errors are intentionally generic at the API.
- 401: login again; 403: role/record permission, temporary password change, or missing CSRF token. 409: duplicate/conflict/deadlock, refresh then retry. 422: invalid input or missing confirmation.
- Restore failure: API fails closed with `restore-in-progress` marker. Stop Apache, inspect the private maintenance.log, restore the safety backup named in the marker using trusted local mysql.exe and backup.cnf, verify database tables and active admin, invalidate sessions (clear session files dedicated to this app or increment all session_version values), then remove marker and restart Apache. SQL DDL restore is not atomic; never delete marker before verified recovery.

## Package contents

- public/: JSON entry point and Apache rewrite config
- app/core.php: PDO, transactions, validation, sessions, errors, audit helpers
- app/auth.php: registration, login, password change
- app/clinic.php: patient, doctor, schedule, appointment and consultation services
- app/admin.php: account, staff and notification services
- app/backup.php: private backup/restore utilities
- config/: local templates (not actual credentials)
- database/: schema and grants
- scripts/: one-time admin bootstrap and scheduled daily backup
- docs/: API, design, requirements mapping, tests and frontend example
- tests/: Postman collection and PHP validation smoke tests

## Scope and limitations

This is a local backend, not a UI. The SRS requires confirmation dialogs, role-specific screens and patient identification in the UI; backend enforces confirm flags, but actual dialogs and page timing must be implemented/tested in the frontend. Notification delivery is in-app only; no email configuration. Fixed 30-minute slots, ISO weekday 1–7, Asia/Manila, 5-minute account lock, one role per user, immutable role after creation and one consultation per appointment are implementation decisions. Doctors can view only patients linked to their Approved/Completed appointments, and only consultations on their assigned appointments. Archived account-linked patients retain access to existing history, but cannot book. Future active appointments remain when doctor is deactivated and require staff cancellation/rescheduling; no automatic deletion. To protect saved consultations, reschedule/cancel is blocked once a consultation exists; complete instead. Those refinements need group approval. The SRS excludes billing, online payments, pharmacy inventory, laboratory results and video consultation. No prescriptions or vital signs added.

Application Admin cannot read diagnosis or treatment notes through the API. A trusted OS/database operator with raw SQL/backup access can read them; do not hand these credentials to application users. Backups are not exposed via a download endpoint. Use HTTPS, restricted network access, strong secrets, OS ACLs, encrypted storage/backups, separate database administration, review and monitoring before any real deployment. This project does not certify Data Privacy Act compliance. PHP lint and pure-function tests were run in a Linux environment; MySQL driver/server and XAMPP are unavailable here, so live SQL import, API integration, restore and performance are pending on your computer.
