# SRS design and data dictionary

Source: SRS-Clinic-gi-add-admin.docx, November 2026, §§2.3, 4–6 and Appendix B. Eight mandatory tables plus notifications (APT-8 recommended). Use table names from §6. The ERD on page 21 incorrectly implies mandatory consultation and mandatory profiles for every user; allow 0..1 consultation and profile, and nullable patient user FK for walk-ins. The four states in Figure 3 are authoritative. No billing/payments/pharmacy/lab/video.

```mermaid
erDiagram
 USERS |o--o| PATIENTS : account
 USERS ||--o| DOCTORS : account
 USERS ||--o| STAFF : account
 DOCTORS ||--o{ DOCTOR_SCHEDULES : availability
 PATIENTS ||--o{ APPOINTMENTS : books
 DOCTORS ||--o{ APPOINTMENTS : attends
 USERS ||--o{ APPOINTMENTS : created_by
 STAFF |o--o{ APPOINTMENTS : approves
 APPOINTMENTS ||--o| CONSULTATION_RECORDS : produces
 USERS |o--o{ ACTIVITY_LOGS : actor
 USERS ||--o{ NOTIFICATIONS : receives
 APPOINTMENTS ||--o{ NOTIFICATIONS : triggers
```

## Data dictionary

Exact data types, lengths, defaults, indexes, nullability and FK actions are in `database/schema.sql`, the authoritative executable data dictionary. All PKs are auto-increment. All FK deletes RESTRICT. Unspecified fields are required unless SQL declares NULL. Roles Patient, Staff, Doctor, Admin; account and doctor status Active/Inactive; appointment status Pending, Approved, Completed, Cancelled.

| Table | Field definitions and constraints |
|---|---|
| users | user_id PK; username unique login; password_hash password hash only; role access category; full_name display name (also permits named admins); status login availability; must_change_password force change; failed_attempts lockout counter; locked_until optional expiry; session_version revokes stale sessions; created_at creation time |
| patients | patient_id PK; user_id nullable unique FK users; full_name, birthdate, sex, contact_no, address basic demographics; is_archived soft deletion |
| doctors | doctor_id PK; user_id unique FK; full_name, specialization, contact_no professional details; status availability |
| staff | staff_id PK; user_id unique FK; full_name, position, contact_no personnel details |
| doctor_schedules | schedule_id PK; doctor_id FK; day_of_week ISO weekday; start_time/end_time interval bounds; index on doctor/day/start |
| appointments | appointment_id PK; patient_id, doctor_id, booked_by FKs; approved_by nullable staff FK; appointment_date/time slot; reason visit reason; status workflow; active_slot generated nullable flag with composite unique key; created_at; approved_at nullable |
| consultation_records | consultation_id PK; appointment_id unique FK; consultation_date; diagnosis; treatment_notes; updated_at |
| activity_logs | log_id PK; nullable user_id FK (unidentified/system); action; optional table_name and record_id are descriptive audit reference, not polymorphic FK; action_time |
| notifications | notification_id PK; user_id and appointment_id FK; message generic status update; is_read; created_at |

Normalization: single-valued fields, distinct entities, single-column primary keys. Patient age is derived, doctor and patient are retrieved through the appointment rather than duplicated in consultation records. The specialization is a single atomic text field as specified (no separate reference catalog needed). Profile names and users.full_name, doctor and account status are deliberate synchronized duplicates across tables, not a strictly minimal normalized conceptual design; updates in supplied API synchronize them. `active_slot` is a generated implementation field, not a conceptual entity. Do not edit through phpMyAdmin in normal use. Profile user_id UNIQUE supports optional 1:1; application validates profile creation with account role. No general DELETE on users, doctors, consultations or appointments.

Concurrency: appointment creation and reschedule/approval use transactions and lock doctor rows for schedule consistency; generated unique key prevents simultaneous active bookings at the same time. Schedule edits use same doctor lock and reject overlaps or removal of future reserved slots. Patient delete and booking serialize on patient row. Appointment state/consultation transitions lock appointment row. Account status updates lock all admins to preserve at least one active admin. Deadlocks return 409 and rollback. Historical bookings and completed consultations remain intact. Direct database writes bypass app business logic and are restricted operationally.

## Traceability matrix

| Requirement | Implementation | Verification |
|---|---|---|
| LOG-1,2 | auth/login, lockout, password_verify | T01–03 |
| LOG-3 | current_user, role, ownership checks; UI role menu pending | T04, T11 |
| LOG-4,5 | auth/register, auth/logout | T01, T04 |
| PAT-1,2,3,4,5 | patients API, PK, search, confirm/delete/archive | T05, T12 |
| PAT-6,7 | patient own scope, admin GET-only | T05, T11 |
| DOC-1,2,6 | admin users and doctors update, status | T06, T13 |
| DOC-3,4,5 | schedules/availability/doctor scope | T06, T07 |
| APT-1,2 | POST appointments, Pending default | T07 |
| APT-3,4,5,6 | approve/reschedule/cancel actions | T08, T09 |
| APT-7; BR-1,2 | generated unique slot, transactional validation | T07, T10 |
| APT-8 | notifications (in-app, no email) | T09 |
| CON-1,2,3,4 | appointment consultation endpoint | T11 |
| CON-5,6; BR-5,6 | strict role/ownership, no DELETE, sanitized audit | T11 |
| TRK-1,2,3 | enum, scoped list/filter | T08 |
| TRK-4,5; BR-8 | complete after record, closed-state rejection | T11 |
| ADM-1,2,3 | users create/update/status, session revocation | T13 |
| ADM-4 | reset/password change, required flag | T02, T13 |
| ADM-5 | staff API | T06 |
| ADM-6; §5.3 | admin-only activity logs | T14 |
| ADM-7; §5.2 | backup/restore + Task Scheduler | T15 |
| ADM-8; BR-11 | transactional active-admin invariant | T13 |
| BR-3,4,7,9,10 | role checks, cancellation, archive, account rules | T04, T08, T12, T13 |
| §5.1 | indexing, paginated lists (200 per request) | T16 pending benchmarks |
| §5.2–5.4 | transactional saves, confirmation flag, session expiry, CSRF, prepared statements, private backup | T03, T04, T10–16; UI and production review pending |

Decisions requiring confirmation: fixed 30-minute booking intervals; lockout duration 5 minutes; only one consultation per appointment; staff/admin cannot erase saved clinical records; archived account-linked patients retain history; application Admin has no raw backup download; staff can book walk-ins, starting Pending. Rescheduling retains status. No clinical data in generic notification/log text. Actual full legal compliance and production readiness require independent review.
