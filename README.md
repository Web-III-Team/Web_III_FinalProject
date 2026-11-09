# Web_III_FinalProject

John Abbott Club Events: six planned services described in
[the Milestone 1 design](milestone-1-design.md).

## Current implementation

### Milestone 3: Registration and Attendance

Dylan's Registration and Attendance work uses separate Domain, Data, and API projects with a React/TypeScript client in `src/ClubEvents.Client`. Registration now supports event settings, sign-up, and cancellation. Attendance business operations arrive in the stacked follow-up PR. Authentication uses validated bearer tokens and named role policies. See [the sprint record](docs/sprints/milestone-3-dylan/README.md) for agents, skills, stories, validation, and remaining integration gates.
Felipe's [Club Registry and Event Planning foundation](docs/clubs-events-setup.md)
adds separate Domain/Data/Api projects and independently runnable health endpoints
for Clubs (5101) and Events (5102), tracked in [issue #23](https://github.com/Web-III-Team/Web_III_FinalProject/issues/23).
These hosts provide liveness and [bearer-token policy checks](docs/clubs-events-security.md).
Club Registry now includes [create/retrieve operations and a generated EF migration](docs/clubs-create-read.md).
Its [management contracts](docs/clubs-organizers-status.md) add organizer assignments,
active/inactive status and eligibility lookup for Event Planning.
Event Planning adds [create/read/edit draft contracts](docs/events-drafts.md),
with ownership checks, Club Registry HTTP eligibility and versioned edits.
Its [publication and cancellation operations](docs/events-lifecycle.md) enforce
eligibility rechecks and atomic state transitions.
Felipe's [React workspace](docs/clubs-events-client.md) provides club/event forms
and Google/Microsoft PKCE sign-in wiring; live provider/database verification remains pending.
Live provider/database verification, the remaining business features, and React integration
remain future checkpoints.


The Feedback API and test project are set up for
[issue #1](https://github.com/Web-III-Team/Web_III_FinalProject/issues/1).
Issue #1 now targets a small, development-only demonstration of the AI-assisted
workflow. The summary service/models/read interface, deterministic sample
repository, `GET /events/{eventId}/feedback-summary`, Swagger, and the
Development-environment plus explicit-opt-in guard are implemented and tested.
The API uses only the sample repository in this demonstration.

The existing PostgreSQL repository, schema/seed scripts, and tests are preserved.
Live Supabase integration, database permissions verification, database TLS
verification, and database-unavailable HTTP behavior are deferred, not completed.
See [database setup](database/feedback/README.md) for future work. Sample data
must never serve as a fallback when a database connection fails. Feedback
submission and the other five services remain planned; Milestone 1 is not complete.

## Fictional sample data

`DevelopmentFeedbackRepository` implements `IFeedbackRepository` with fixed,
nonpersistent records. It does not read or seed a database or call other services.

| Event ID | Ratings | Count | Average | Counts for 1, 2, 3, 4, 5 |
|---|---|---|---|---|
| `11111111-1111-4111-8111-111111111111` | 5, 5, 3 | 3 | 13/3 (no explicit rounding) | 0, 0, 1, 0, 2 |
| `22222222-2222-4222-8222-222222222222` | 1 | 1 | 1 | 1, 0, 0, 0, 0 |
| Any unknown valid UUID | none | 0 | null | 0, 0, 0, 0, 0 |

These match the examples in the preserved manual development SQL seed, but no
SQL is executed by the sample repository.

## Build

Install .NET SDK 10.0.400 (or a later patch in the same feature band), then run:

```sh
dotnet restore ClubEvents.slnx
dotnet build ClubEvents.slnx --no-restore
```

The API lives in `src/Feedback.Api`; summary unit tests live in
`tests/Feedback.Api.Tests`. After building, run:

```sh
dotnet test ClubEvents.slnx --no-build --no-restore
```

Unit tests require no database. PostgreSQL integration tests are explicitly
skipped until the two isolated test connections documented in the database setup
guide are configured. HTTP and configuration tests use an in-process test server
and require no live database.

## Run the development demo

From the repository root after building:

```sh
dotnet run --project src/Feedback.Api --no-build --no-restore --launch-profile sample
```

This explicitly named profile sets `ASPNETCORE_ENVIRONMENT=Development` and
`Feedback__UseSampleData=true` and listens on `http://localhost:5106`.
The setting defaults to **false** in appsettings.json; Development alone does
not enable samples. Missing, false, or malformed sample-mode settings, or any
non-Development environment, stop startup with a clear configuration error.
The API does not connect to a database, regardless of any connection string.
Unsupported database mode is rejected; there is no fallback from database
failure to samples. Startup and Swagger label all data as fictional and
nonpersistent. Stop the process with Ctrl+C when finished.

- Swagger UI: <http://localhost:5106/swagger/index.html>
- OpenAPI document: <http://localhost:5106/swagger/v1/swagger.json>
- Example summary: <http://localhost:5106/events/11111111-1111-4111-8111-111111111111/feedback-summary>

In Swagger, expand the GET operation, click **Try it out**, paste a sample event
ID from the table above, and click **Execute**. The first sample returns:

```json
{"eventId":"11111111-1111-4111-8111-111111111111","responseCount":3,"averageRating":4.333333333333333,"ratingCounts":{"1":0,"2":0,"3":1,"4":0,"5":2}}
```

An unknown valid UUID returns 200 with count 0, average null, and five zero
counts. A malformed or all-zero UUID returns 400 with exactly these fields:

```json
{"status":400,"title":"Invalid event ID","code":"invalid_event_id"}
```

The route requires an event ID; an omitted path segment is an unmatched route.
The endpoint takes no request body and makes no writes or cross-service calls.

### Optional local HTTPS

If you want local HTTPS, install/trust the .NET development certificate yourself
using `dotnet dev-certs https --trust`, then run:

```sh
dotnet run --project src/Feedback.Api --no-build --no-restore --launch-profile sample-https
```

That profile uses `https://localhost:7106/swagger/index.html`. Do not bypass
certificate warnings. Local HTTPS was **not smoke-tested** in this checkpoint:
`dotnet dev-certs https --check` found no valid certificate. The HTTP demo on
localhost:5106 and Swagger were smoke-tested successfully. This is separate
from the deferred Supabase/database TLS checks.

## Latest checkpoint verification

- Build: 0 warnings, 0 errors.
- Tests: **36 passed, 0 failed, 4 skipped** (the skipped tests require isolated PostgreSQL connections).
- Live HTTP smoke tests: both sample events and an unknown event returned 200;
  malformed/all-zero IDs returned the documented 400; OpenAPI returned 200;
  Swagger rendered and its Try it out operation returned the expected summary.
- Unexecuted: live PostgreSQL integration/permissions/TLS/seed verification and
  local HTTPS smoke test. Milestone 1 is not complete. See the
  [review record](docs/feedback-summary-review.md) for findings and deferred work.

The initial sandboxed HTTP-test run could not write to the Windows .NET event
log (8 failures). The same tests passed after rerunning outside that sandbox
with permission. This is recorded separately from application test results.
