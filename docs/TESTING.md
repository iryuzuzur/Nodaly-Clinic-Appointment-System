# Verification plan

All cases below must be executed against disposable local data. Run `C:\xampp\php\php.exe tests\validation.php` for pure PHP smoke tests. PHP lint and pure-function validation were executed in the build environment; database/API tests were not. Record actual HTTP status, result and date in a test report. Keep different cookies/sessions for each test actor (separate browser profiles or Postman cookie jars). Never use actual patient data.

| ID | Scenario | Expected result |
|---|---|---|
| T01 | GET health; bootstrap; valid login; wrong password; patient register; duplicate username | 200 health, 200 login, 401 wrong, 201 register, 409 duplicate |
| T02 | Login with temporary password; attempt protected operation; change password; old password login; new password login | 403 before change, 200 change, old 401, new 200 |
| T03 | Five wrong passwords on test user; immediately try correct password; retry after 5 minutes; idle 15 minutes then GET auth/me | 401 while locked, succeeds after lock, 401 after inactivity |
| T04 | Attempt staff account self-registration role injection; write without CSRF; logout; use old session | registration can only create Patient, 403 missing CSRF, 401 after logout |
| T05 | Staff add/search/edit patient; patient read/update own; other patient ID attempt; admin write attempt | 201/200, own allowed, other 403, admin 403 |
| T06 | Admin create doctor/staff; staff edit schedule; overlapping schedule; doctor sees own; staff doctor profile edit | 201, 201, 409, 200, 403 |
| T07 | Set Monday 09–12 schedule; list next future Monday availability; book 09:00; rebook same slot; outside hours | 09:00 listed before booking, 201 Pending, slot gone, 409 duplicate/outside |
| T08 | Staff approve; reschedule; patient cancel own; attempt approval of cancelled; cancel another patient's | 200 Approved, date changes but status retained, 200 Cancelled, 409 closed, 403 other |
| T09 | Cancel without confirm; cancel confirmed; list patient notifications | 422 then 200, notification received |
| T10 | Two distinct authenticated patients attempt same free doctor/date/time concurrently (run two simultaneous HTTP requests with independent sessions); repeat with rescheduling | Exactly one succeeds; other 409; query SQL to verify one active record. Test schedule update during booking, verify no inconsistent reservations. |
| T11 | Doctor complete before consultation; add consultation; duplicate POST; edit; patient own read; staff/admin/other doctor read; attempt DELETE; complete; approve completed | 409, 201, 409, 200, 200, 403, denied, 200 Completed, 409 closed |
| T12 | Staff delete no-history walk-in with confirm; delete patient with appointment; attempt book archived | deleted, archived and existing history remains, 409 booking |
| T13 | Admin update user; deactivate test doctor; login and existing cookie; reset password; try deactivating sole admin; two admins concurrently try to deactivate each other | 200, both old/new access denied, reset requires change, last admin remains. Concurrent test may return 409 or 422; verify one active admin remains. |
| T14 | Admin GET logs; Staff GET logs; inspect log data for diagnosis/password | 200, 403, no protected contents |
| T15 | Admin backup; confirm restore of controlled disposable backup; check data/active admin; check old session; test failed restore on disposable environment; scheduled task Run | backup file private; expected snapshot restored; old sessions invalid; fail-closed marker on failure; scheduled backup created |
| T16 | Insert 10,000 synthetic patient records into disposable DB using seed script; benchmark patient search and normal pages with 20 distinct sessions | record page <=3 seconds and search <=5 seconds if achieved; record percentile latency and errors; frontend page timing requires frontend |

Concurrency: use distinct cookie sessions, not two requests sharing one PHP session (PHP session locking can serialize those). Example tools: Postman runner for individual calls, Apache JMeter or a small local load script for concurrency. Verify status transitions and actual SQL invariants after tests. Restore tests must never run against the only copy of important data. No claim of meeting performance targets until measured.
