# Nodaly final-web test compatibility update

Copy the C# folders and GlobalUsings.cs into your existing NUnit project. Do not overwrite the web project. Existing schema and demo data do not need to be rerun. Run SQL/verify-fixtures.sql first. If QA fixtures are absent, run SQL/qa-fixtures.sql once on a dedicated test database with demo data. If partially seeded, use a fresh isolated database instead of rerunning the non-idempotent seed. The fixed-date F06 and TC19 fixtures require fresh seed data for each full run; TC19 changes its seeded appointment to Completed.

Start the HTTPS web profile (https://localhost:7090) or override NODALY_BASE_URL to http://localhost:5216. Use existing Microsoft.Playwright, NUnit and NUnit adapter packages. Run nonparallel in Test Explorer.

Changes: letters-only generated patient names matching final server and browser validation; corrected signup error selector; current dashboard user/logout selectors; doctor selection handles the separate schedule step; asynchronous assertions no longer use async-void delegates; consultation POST waits for navigation; F06 does not depend on common doctor setup; stale active common QA bookings cleaned by default (disable NODALY_CLEAR_STALE_BOOKINGS if desired).

Static source review only. No .NET SDK or live MySQL/browser execution available in this environment; compile and run locally. Existing test requirements retained.
