# Event publication and cancellation

Owner: Felipe. Work item: [#28](https://github.com/Web-III-Team/Web_III_FinalProject/issues/28). Builds on [draft creation and editing](events-drafts.md).

## Contracts

Both operations require the EventsWrite policy (trusted organizer/staff role and authenticated subject), a valid nonzero actor UUID, and event ownership. Staff may inspect another organizer's draft but cannot publish/cancel it. Send the last observed positive revision as JSON `{"version":1}`.

| Operation | Allowed state | Result |
|---|---|---|
| POST /events/{id}/publish | draft | 200 event DTO, status `published`, revision advanced by one |
| POST /events/{id}/cancel | draft or published | 200 event DTO, status `cancelled`, revision advanced by one |
| POST /events/{id}/cancel | already cancelled | 200 current cancelled DTO, no revision change |

The DTO remains `{id,clubId,organizerId,title,description,startsAt,endsAt,status,version}`. Repeated cancellation accepts a previous positive revision once the event is already cancelled; malformed/missing/nonpositive revision is still invalid. The ownership check happens before idempotent success. Cancellation never reopens an event. Published/cancelled events cannot be edited, and only drafts can be published.

Malformed/zero event IDs use `400 / invalid_event_id`; invalid actor UUIDs `403 / invalid_actor_identity`; missing/null/nonpositive/unusable version `400 / invalid_event_version`; wrong owner `403 / event_forbidden`; missing event `404 / event_not_found`; non-draft publication `409 / event_not_draft`; stale/racing revisions `409 / event_conflict`. Expected storage outage uses `503 / storage_unavailable`. Business errors use `{status,title,code}`; framework JSON binding and authentication retain their standard error handling.

## Eligibility and consistency

Publication rechecks the event's saved club and organizer via the same protected Club Registry HTTP client used for creation. It does not accept replacement IDs in the action body. The caller's validated bearer token is forwarded only to the configured trusted dependency, with redirects disabled, HTTPS restrictions, timeout and response-size limits. Matching response IDs and explicit active/assignment flags are required.

Inactive clubs return `409 / club_inactive`, absent assignment `409 / organizer_not_assigned`, missing club `404 / club_not_found`, and unavailable/malformed/mismatched dependency responses `503 / dependency_unavailable`. No state transition is saved for these failures. Configure `Services__Clubs__BaseUrl` and provider/database settings as described in the draft setup.

Cancellation is local and does not require Club Registry availability. It does not cancel venue bookings, registrations or attendance sessions, and does not contact those services. Organizers coordinate those consequences manually under the original service-boundary agreement. No room-booking prerequisite for publication is introduced.

The repository atomically compares event ID, organizer, expected state and version, then updates only state and version. Concurrent edits and publication/cancellation cannot overwrite each other or restore an old state. A failed compare returns a conflict; cancellation may reload to recognize a concurrent successful cancellation and return its unchanged result. Content and ownership are not replaced by a state transition.

Eligibility is a point-in-time check across services, not a distributed transaction. Club deactivation immediately after an accepted check is not made atomic with publication; later deactivation does not automatically cancel published events.

## Reads and downstream integration

Authenticated student/organizer/staff roles can read a published event through GET /events/{id}, exposing the stable publication status needed by Registration. Nonpublished events remain visible only to their owner or staff; the read path is local even if Club Registry is unavailable. Registration must continue to reject anything it cannot verify as published and apply its own organizer/ownership rules. No Registration implementation is changed here.

No new database migration is expected: the initial Events schema already contains all three states and its revision column. Existing migrations still need explicit application and live verification. Runtime does not auto-migrate, seed or fall back to samples.

## Verification scope

Domain tests cover cancellation idempotence, revisions and invalid transitions. HTTP tests use real bearer validation and isolated test repositories for policies, ownership, dependency rejection, race handling, local cancellation and published reads. A two-host test connects the actual Events HTTP adapter to the actual Club Registry API through an in-process HTTP handler with test-only data and signing keys. This checks the route, DTO, authentication and forwarding contract without claiming a live provider or database.

PostgreSQL lifecycle/race tests remain opt-in through verified dedicated `EVENTS_TEST_CONNECTION` databases. Missing configuration is reported as skipped, never as successful live verification. Real Supabase/JWKS, social login, browser views, persisted integration, permissions/TLS and teammate approval remain outstanding. This completes the planned basic backend lifecycle capabilities; it does not complete the full Milestone 3 submission.

Verified November 5, 2026: solution build passed with zero warnings/errors. Full suite: 285 passed, zero failed, 16 skipped. Breakdown: Events domain 20; Events integration 130 passing plus six PostgreSQL skips; Clubs domain 19; Clubs integration 80 passing plus six skips; Feedback 36 passing plus four skips. The first full run passed, including the actual two-host HTTP contract and edit/publish/cancel race cases.

`dotnet ef migrations has-pending-model-changes --project src/Events.Data --startup-project src/Events.Api` reported no model changes, using an explicit nonconnecting design-time placeholder. This checks the model against the committed snapshot, not an actual database. No new migration was generated or applied. Production project references remain service-local; only the Events integration-test project references Clubs.Api to run the HTTP contract test. Its JWT keys and repositories remain test-only.

A separate read-only Codex review following the repository review-agent instructions found no blocking/actionable defects. Human local verification and teammate PR signoff remain pending.
