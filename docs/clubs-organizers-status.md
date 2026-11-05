# Club organizer assignments, status and eligibility

Owner: Felipe. Work item: [#26](https://github.com/Web-III-Team/Web_III_FinalProject/issues/26). Builds on [create/retrieve](clubs-create-read.md).

## Contracts and permissions

| Operation | Policy | Request | Successful response |
|---|---|---|---|
| POST /clubs/{id}/organizers | ClubsAdmin: staff | `{organizerId}` as a UUID string | 200 `{clubId,organizerId}` |
| PATCH /clubs/{id}/status | ClubsAdmin: staff | `{isActive}` as an explicit boolean | 200 `{id,name,isActive}` |
| GET /clubs/{id}/organizers/{organizerId}/eligibility | ClubsRead: student/organizer/staff | None | 200 `{clubId,organizerId,isActive,isOrganizer}` |

All policies also require a validated bearer token and nonblank subject. Acting identity is taken from validated claims; the organizer ID identifies the assignment target, not the actor. The endpoint does not create identity-provider accounts or elevate their token role. Administrative assignment and provider-side role issuance are separate controls.

IDs must be valid, nonzero UUIDs. Invalid club IDs return `400 / invalid_club_id`; invalid organizer IDs `400 / invalid_organizer_id`; omitted/null status `400 / invalid_club_status`; unknown clubs `404 / club_not_found`; duplicate assignments `409 / duplicate_organizer`. Expected storage failures return safe `503 / storage_unavailable`. Domain/application errors use `{status,title,code}`; malformed JSON/type binding uses ASP.NET Core's normal 400 handling. Missing/invalid tokens return 401 and insufficient permissions 403.

Staff can assign organizers to active or inactive clubs. Deactivation preserves assignments; repeating the same status is harmless. Eligibility reports two independent facts: an inactive club can return `isActive:false,isOrganizer:true`. A nonmember returns `isOrganizer:false`; it is not a missing-resource error. An unknown club returns 404 rather than pretending to be inactive.

Event Planning must require both `isActive` and `isOrganizer` before creating/publishing. It must also check that returned IDs match its request. This lookup is a point-in-time check; later changes do not automatically cancel existing events or guarantee a distributed transaction. Event Planning will consume this endpoint through REST, using an agreed authenticated caller contract. No cross-service database queries are permitted. Live service credentials/token forwarding remain an integration decision.

## Persistence and migrations

ClubOrganizer belongs to the pure Domain layer and validates identifiers. EF maps the relation to `clubs.organizer` with a composite key on `(club_id,organizer_id)` and a local foreign key to `clubs.club`. The organizer ID is an external identity reference and has no database foreign key to Supabase Auth or another service. Deleting a club through future permitted database maintenance cascades its owned assignments; this slice exposes no delete endpoint.

The database key prevents concurrent duplicate assignments. The repository recognizes only the named assignment key as a duplicate and only the named local club foreign key as a missing club; other failures remain defects. Eligibility is projected in one database query so active status and membership use the same statement snapshot. Status updates preserve the club's name and identity.

Use the same explicit EF tooling and connection configuration as [create/retrieve setup](clubs-create-read.md). Review the generated migration, then apply it to the intended database with `dotnet ef database update --project src/Clubs.Data --startup-project src/Clubs.Api`. Nothing migrates or seeds on API startup. Schema permissions and validated database TLS remain required.

## Verification scope

Unit tests cover organizer identifier validation and repeatable active/inactive transitions. HTTP tests use real bearer validation plus isolated test-only repositories to cover the management lifecycle, duplicate concurrency, ID/status validation, permission boundaries, and safe storage failures. Such HTTP concurrency checks do not prove the actual PostgreSQL constraint.

Opt-in PostgreSQL tests use the existing `CLUBS_TEST_CONNECTION` guard and verify a dedicated `clubs_test` or `clubs_test_*` database before migrations/writes. They exercise persisted assignments/status, concurrent uniqueness and missing-club foreign-key behavior. If no test connection is available, those checks remain skipped, not passed. Existing destination checks and cleanup of only random owned IDs remain in force.

React management views, actual Supabase role/identity verification, Event Planning HTTP integration, live database permissions/TLS and teammate approval remain subsequent work. This checkpoint completes the planned basic management backend contracts, not the full Club Registry UI or milestone.

Verified November 5, 2026: solution build passed with zero warnings/errors. Full suite: 171 passed, zero failed, ten skipped (six Clubs and four Feedback PostgreSQL tests lack isolated connections). Breakdown: Clubs domain 19; Clubs integration 80 passing plus six skipped; Events 36; Feedback 36 passing plus four skipped. The generated `AddClubOrganizers` migration was inspected and adds only the owned relation, composite key/check and local foreign key. It was not applied to a live database. A separate read-only Codex review following the repo review-agent instructions found no blocking/actionable defects. Human verification and teammate PR signoff remain pending.
