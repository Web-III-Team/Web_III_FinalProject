# Event Planning drafts

Owner: Felipe. Work item: [#27](https://github.com/Web-III-Team/Web_III_FinalProject/issues/27). Depends on the [Club Registry eligibility contract](clubs-organizers-status.md).

## Public contracts

| Operation | Policy | Additional resource rule |
|---|---|---|
| POST /events | EventsWrite: organizer/staff | Organizer ID must equal the validated actor UUID; Club Registry must confirm active club and assignment |
| GET /events/{id} | EventsRead: student/organizer/staff | Drafts/nonpublished events are visible only to their owner or staff; published events allow normal read roles |
| PUT /events/{id} | EventsWrite: organizer/staff | Owner only, draft only, matching expected version |

All actors need a valid nonzero UUID `sub` for event operations. Creating or editing on behalf of another organizer is not enabled, including for staff. Staff inspection does not grant edit authority over another organizer's draft. Body/header identity fields cannot replace the validated subject.

Create accepts `clubId`, `organizerId`, `title`, optional `description`, `startsAt`, `endsAt`. Response is 201 with `Location: /events/{id}` and `{id,clubId,organizerId,title,description,startsAt,endsAt,status,version}`. Initial status is `draft`, version is 1. GET returns the same DTO. Titles are trimmed and limited to 1-200 UTF-16 code units without internal control characters; descriptions are optional trimmed text up to 2000 code units with no NUL. Text must be valid Unicode. UTC times are truncated to PostgreSQL microsecond precision and must end strictly after a nondefault start.

PUT accepts only mutable content (`title`, `description`, `startsAt`, `endsAt`) and the last observed positive `version`. It is a full content replacement, not a partial patch. Club and organizer remain immutable. A successful edit returns 200 with version advanced by one. Reusing an old version returns 409; reload the current event before retrying. The storage update checks draft status and version atomically, preventing lost updates or edits after a concurrent state transition. There is no draft-list endpoint in this slice.

Business failures use `{status,title,code}`: invalid content `400 / invalid_event`, missing/invalid version `400 / invalid_event_version`, malformed/nonzero-ID failures `400 / invalid_event_id`, `invalid_club_id` or `invalid_organizer_id`; invalid validated-sub UUID `403 / invalid_actor_identity`; ownership denial `403 / event_forbidden`; missing event `404 / event_not_found`; non-draft edit `409 / event_not_draft`; revision conflict `409 / event_conflict`. Dependency failures use `503 / dependency_unavailable`, missing club `404 / club_not_found`, inactive club `409 / club_inactive`, and absent assignment `409 / organizer_not_assigned`. Expected storage failure is `503 / storage_unavailable`. Framework JSON/type-binding errors use normal ASP.NET Core 400 handling; authentication/role middleware uses standard 401/403.

Publishing/cancellation HTTP endpoints remain subsequent work. A pure domain publication transition exists to enforce and test the non-draft edit invariant; it does not expose publication through this API. No automatic booking/registration cancellation or venue approval prerequisite is added.

## Club Registry HTTP dependency

Set `Services__Clubs__BaseUrl` to the trusted Club Registry base URL. Deployed environments require HTTPS; Development/Testing permit HTTP only for loopback. URLs with credentials, query or fragment are rejected. Redirect following is disabled and requests have a bounded timeout. The client's actual validated bearer token is forwarded only on the request to this configured dependency, never as a global shared header. Both APIs must be configured to trust the same relevant issuer/audience/roles for this caller-token integration.

On creation, Events calls `GET /clubs/{clubId}/organizers/{organizerId}/eligibility`. A successful response must contain matching IDs and explicit `isActive`/`isOrganizer` flags. Missing flags, wrong IDs, malformed responses, missing/unsafe configuration, network errors, timeouts and unexpected HTTP statuses are dependency failures; none is successful eligibility and none saves an event. A missing club is 404; inactive/unassigned results are conflicts. Client-request cancellation propagates rather than becoming a successful fallback or a storage write.

Reads and edits are local; they do not call Club Registry. Club/organizer references cannot change during an edit. Publication must recheck eligibility in the next checkpoint. These point-in-time checks do not constitute a cross-service transaction: later club deactivation does not automatically modify existing event drafts.

Caller-token forwarding is the current bounded integration choice, not a provisioned machine identity. Live provider claim issuance, Google/Microsoft login, authenticated service integration and browser session flow still need actual setup and verification.

## Storage and tooling

Configure `ConnectionStrings__EventsDb` outside source control. Runtime persistence requires `SSL Mode=VerifyFull` outside Development/Testing. Use a role restricted to the owned `events` schema. Missing configuration is a safe storage failure when an operation resolves persistence; `/health` remains host liveness without promising readiness.

```powershell
dotnet tool restore
dotnet restore ClubEvents.slnx
dotnet build ClubEvents.slnx --no-restore
dotnet ef migrations script --project src/Events.Data --startup-project src/Events.Api
dotnet ef database update --project src/Events.Data --startup-project src/Events.Api
dotnet run --project src/Events.Api --no-build --no-restore --launch-profile http
```

Review and apply migrations explicitly to the intended database. No startup migrations, seed data, sample repository, or database-failure fallback is added. `events.event` has external club/organizer IDs without cross-service foreign keys, a version concurrency token and local constraints. Design-time tooling requires the Events connection environment variable; it never supplies a default database.

Swagger: http://localhost:5102/swagger/index.html in Development. Use a real configured provider-issued bearer token for live operations. Real credentials and tokens do not belong in repository files or chat.

## Verification scope

Domain tests exercise input, UTC/precision, immutable ownership, draft-only edits and versioning. HTTP tests use the real bearer handler with test-only keys, a controlled dependency handler and isolated test repositories. They cover ownership/role denial, invalid inputs, no-write dependency failures, conflicts and response shape. HTTP/client fixtures are not proof of a working Supabase issuer or actual PostgreSQL persistence.

Live PostgreSQL checks are opt-in through `EVENTS_TEST_CONNECTION`, which must target a verified dedicated `events_test` or `events_test_*` database before migrations/writes. Cleanup is restricted to generated IDs; no schema/database deletion is permitted. Missing test settings cause explicit skips; configured but broken connections fail. Actual migration execution, persistent reload, database concurrency, permissions and TLS remain unverified until these checks run.

React draft views, publish/cancel operations, live provider/database integration, and human/peer signoff remain later work. This checkpoint does not complete the full Milestone 3 journey.

Verified November 5, 2026: solution build passed with zero warnings/errors. Full suite: 248 passed, zero failed, 13 skipped (three Events, six Clubs and four Feedback PostgreSQL checks). Breakdown: Events domain 18; Events integration 95 passing plus three skipped; Clubs domain 19; Clubs integration 80 passing plus six skipped; Feedback 36 passing plus four skipped. The tool-generated initial migration was inspected and contains only the owned events schema/table and local constraints; it was not applied to a live database.

The first run caught two fixture issues: a lone-surrogate attribute value was altered by metadata serialization, and a failed-host auth-configuration assertion raced with host disposal. Fixed: construct invalid UTF-16 at runtime, and resolve the actual named bearer options for deterministic configuration validation in both service suites. Exception assertions remain, and production validation/ValidateOnStart remains unchanged. No production Club Registry behavior changed.

A separate read-only Codex review following the repository review-agent instructions found no blocking/actionable defects. Migration execution, live persistence/concurrency, TLS handshakes and actual provider/service authentication remain unexecuted, not passed checks. Human local verification and teammate approval remain pending.
