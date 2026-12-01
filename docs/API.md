# REST API contract

Base `http://localhost/clinic-management/api`. Content-Type application/json for writes. Cookie persisted by browser/Postman. `POST /auth/login` returns `data.csrf`; use `X-CSRF-Token` for all authenticated writes, including logout. GET does not need CSRF. JSON success envelope `{ "success": true, "data": ... }`; error `{ "success": false, "error": {"message":"Access denied"} }`. 200 success, 201 creation, 400 malformed JSON, 401 invalid/expired login, 403 unauthorized/CSRF/password-change-required, 404 missing, 405 method, 409 conflict, 413 oversized payload, 415 wrong media type, 422 invalid field, 500 server error, 503 maintenance. Never render untrusted API strings as HTML; use textContent. Every list supports offset where documented (max 200 results per page).

P=Patient, S=Staff, D=Doctor, A=Admin, *=authenticated. Patient/doctor records scoped by ownership. `id` positive integer; date YYYY-MM-DD; time HH:MM or HH:MM:00. Names max 150 bytes, contact max 30, address max 255, username 3–50 allowed characters, password 8–72 bytes, reason max 2000, clinical text max 12000 bytes. All fields in example bodies required unless stated. Examples are fictional. Roles and status case-sensitive. Query parameters must be URL encoded.

| Method and path | Roles | Body / query | Response data | SRS |
|---|---|---|---|---|
| GET /health | public | none | server, database | §2.4 |
| POST /auth/register | public | username,password,full_name,birthdate,sex,contact_no,address | patient_id,user_id | LOG-4 |
| POST /auth/login | public | username,password | user_id,role,must_change_password,csrf | LOG-1,2 |
| GET /auth/me | * | none | user_id,username,role,must_change_password,csrf | LOG-3 |
| POST /auth/change-password | * | current_password,new_password | login_required | ADM-4 |
| POST /auth/logout | * | {} | logged_out | LOG-5 |
| GET /patients | * | q, archived=1, offset optional | array of allowed profiles | PAT-3,6,7 |
| GET /patients/{id} | * | none | profile | PAT-3,6,7 |
| POST /patients | S | full_name,birthdate,sex,contact_no,address | patient_id | PAT-1,5 |
| PUT /patients/{id} | S,P-own | same as POST | patient_id | PAT-2,6 |
| DELETE /patients/{id} | S | confirm:true | archived or deleted | PAT-4,BR-7 |
| GET /doctors | * | offset optional | doctor profile array | DOC-1,5 |
| GET /doctors/{id} | * | none | doctor profile | DOC-1,5 |
| PUT /doctors/{id} | A | full_name,specialization,contact_no,status | doctor_id | DOC-1,2,6 |
| GET /doctors/{id}/schedules | * | none | schedule array | DOC-3,5 |
| POST /doctors/{id}/schedules | S,A | day_of_week,start_time,end_time | schedule_id | DOC-3 |
| PUT /doctors/{id}/schedules/{sid} | S,A | same as POST | schedule_id | DOC-3 |
| GET /doctors/{id}/availability | * | date | date,available_times | DOC-4 |
| GET /appointments | * | patient_id,doctor_id,date,status,offset optional | appointment list, patient/doctor names | TRK-2,3 |
| GET /appointments/{id} | * | none | appointment | TRK-2,3 |
| POST /appointments | P,S | doctor_id,appointment_date,appointment_time,reason, patient_id (required for S, ignored for P) | appointment_id,status | APT-1,2,7 |
| PATCH /appointments/{id}/approve | S | {} | appointment_id,status | APT-3 |
| PATCH /appointments/{id}/reschedule | S | appointment_date,appointment_time | appointment_id,status | APT-4 |
| PATCH /appointments/{id}/cancel | P-own,S | confirm:true | appointment_id,status | APT-5,6 |
| PATCH /appointments/{id}/complete | D-own | {} | appointment_id,status | TRK-4 |
| GET /appointments/{id}/consultation | P-own,D-own | none | consultation record | CON-3,4,5 |
| POST /appointments/{id}/consultation | D-own | consultation_date,diagnosis,treatment_notes | consultation_id | CON-1 |
| PUT /appointments/{id}/consultation | D-own | same as POST | consultation_id | CON-2 |
| GET /users | A | offset optional | user list (no hash) | ADM-1,2 |
| GET /users/{id} | A | none | user metadata | ADM-2 |
| POST /users | A | username,password,full_name,role, plus specialization/contact_no for Doctor; position/contact_no for Staff | user_id,profile_id,must_change_password | ADM-1,5,DOC-1 |
| PATCH /users/{id} | A | username,full_name | user_id | ADM-2 |
| PATCH /users/{id}/status | A | status, confirm:true if Inactive | user_id | ADM-2,3,8 |
| PATCH /users/{id}/reset-password | A | password | user_id | ADM-4 |
| GET /staff | A | offset optional | staff array | ADM-5 |
| GET /staff/{id} | A | none | staff record | ADM-5 |
| PUT /staff/{id} | A | full_name,position,contact_no | staff_id | ADM-5 |
| GET /notifications | * | offset optional | own notification list | APT-8 |
| PATCH /notifications/{id} | * | {} | notification_id,is_read | APT-8 |
| GET /activity-logs | A | offset optional | audit metadata list | ADM-6 |
| GET /backups | A | none | filename,bytes,created_at list | ADM-7 |
| POST /backups | A | {} | filename | ADM-7 |
| POST /backups/restore | A | filename,confirm:true | restored,safety_backup,login_required | ADM-7 |

The Postman collection includes requests and example JSON bodies for all routes. For a successful example, POST /appointments `{"doctor_id":1,"appointment_date":"2027-01-04","appointment_time":"09:00","reason":"Routine visit"}` returns HTTP 201 `{"success":true,"data":{"appointment_id":1,"status":"Pending"}}` if the authenticated patient and slot are valid. Repeating an active slot returns 409 with a generic conflict message. Staff/admin attempting GET consultation returns 403. Date examples are illustrative; choose a future date relative to actual server time. GET consultation history: list own appointments and fetch authorized individual consultation records. No direct database access from frontend.
