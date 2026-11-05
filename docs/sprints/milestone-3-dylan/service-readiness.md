# Registration and Attendance service readiness

Branch: `feature/milestone-3-layered-service-development`. Scope: Dylan's Registration and Attendance services and their React screens.

## Implemented

- Registration has Domain, Data, and Api layers; a published-event check before setup; capacity/window validation; signup, own cancellation, protected reads, and EF Core migrations. Concurrent signups reserve capacity atomically. The client exposes setup, signup, and cancellation.
- Attendance has Domain, Data, and Api layers; a published-event check before session creation; open/read/idempotent close; registration eligibility over HTTP; duplicate-safe check-in; protected attendance reads; and EF Core migrations. The client exposes session management and check-in.
- Both APIs validate the configured JWT issuer/audience and trusted role claim. `/health` remains public. Development in-memory repositories allow local feature work without a database; production uses Postgres.
- Both APIs serve Swagger UI and OpenAPI JSON in Development, with business route summaries, request/response types, and key error responses.

## Verified on November 5, 2026

- Registration unit: 2 passed; integration: 46 passed. The integration suite now exercises actual setup, signup, ownership, cancellation, authorization, and dependency-failure HTTP routes.
- Attendance unit: 2 passed; integration: 42 passed. The integration suite now exercises actual session, check-in, ownership, authorization, and dependency-failure HTTP routes.
- Client: 12 tests passed, including seven React form tests for protected controls, submissions, status displays, and error displays.
- Whole solution: 128 .NET tests passed, zero failed; four pre-existing Feedback database tests skipped.
- Registration and Attendance API builds: zero warnings/errors. Client TypeScript and Vite build: passed. Vite reports a non-blocking bundle-size warning.
- Whole-solution build: succeeded with zero warnings/errors. The .NET test host ran successfully outside the restricted sandbox. The client build passes with Vite's non-blocking bundle-size warning.

## Integration before a pull request is considered ready

1. Set `EventPlanning:BaseUrl` to Felipe's running Event Planning API and verify its `GET /events/{id}` response has `id` and `status: published`. Until then, event setup and session open return 503 without writing.
2. Set `Registration:BaseUrl` for Attendance in each environment (development defaults to `http://localhost:5104`). Check-in forwards the staff/organizer bearer token to Registration's protected read endpoint; verify both services accept the same issuer/audience and that the Registration URL is trusted.
3. Configure connection strings securely, apply the Registration and Attendance EF migrations to the intended database, and run the two APIs against it. No live database migration has been applied yet.
4. The free Supabase OAuth server and public local client are configured, and the browser reaches the consent sign-in page. Create an application test user, assign its trusted role, then test callback, claims, and the full setup → signup → session → check-in → close flow. Browser login is not verified end to end yet.
5. Obtain required teammate contract/review signoffs and complete the Milestone 3 evidence/report gates. Do not mark these complete based on local tests alone.

No Python or paid services are required by this implementation.
