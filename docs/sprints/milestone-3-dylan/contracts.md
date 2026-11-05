# Draft API contracts and security decisions

Status: proposal for Gate 1; not an implemented or team-approved contract.
Security checkpoint: /health and /access are implemented. Business endpoints below remain proposals. Named operation permissions now use validated top-level user_role claims, not provider-issued scopes; see [exact policy mapping and setup](security-setup.md). Role checks do not replace future record ownership/event authorization.
Owner: Dylan. Coordinate Event Planning with Felipe and Feedback consumers with Jaden.

## Boundaries

Create Registration.Domain/Data/Api and Attendance.Domain/Data/Api under src/, with separate unit/integration projects under tests/. Data references its Domain; Api references its Data and Domain as needed. Domain has no external dependencies. Neither API references the other API assembly. React lives in src/ClubEvents.Client/ and uses HTTP exclusively. Each API starts independently; unavailable required remote checks fail with 503 and no write. Proposed ports remain Registration 5104 and Attendance 5105.

## Proposed endpoints

| Endpoint | Request | Success DTO | Required permission |
|---|---|---|---|
| POST /registration-events | eventId, capacity, opensAt, closesAt | 201: same fields | registration.manage |
| GET /registration-events/{eventId} | none | 200: settings and remainingCapacity | registration.read |
| POST /registrations | eventId; student identity comes from token | 201: id, eventId, studentId, status, createdAt | registration.write |
| GET /registrations/{id} | none | 200: registration DTO | registration.read plus ownership or explicit staff access |
| POST /registrations/{id}/cancel | none | 200: registration DTO | registration.write plus ownership |
| POST /check-in-sessions | eventId | 201: eventId, status, openedAt, closedAt | attendance.manage |
| GET /check-in-sessions/{eventId} | none | 200: session DTO | attendance.read |
| POST /check-in-sessions/{eventId}/check-ins | registrationId | 201: id, eventId, registrationId, checkedInAt | attendance.write |
| GET /attendance/{id} | none | 200: attendance DTO | attendance.read plus record access policy |
| POST /check-in-sessions/{eventId}/close | none | 200: session DTO | attendance.manage |
| GET /health (each API) | none | 200: status only | intentionally public |

Errors: 400 invalid input, 401 missing/invalid token, 403 insufficient permission/ownership, 404 missing resource, 409 state conflict, 503 required dependency unavailable. Error DTO: status, title, code. IDs are UUIDs and timestamps UTC. Repeated cancellation and closure are idempotent; reopening a closed session is out of scope pending agreement.

## Decisions required before implementation

- Confirm Event Planning's published-event lookup and DTO; Registration uses it before configuring signups.
- Confirm a least-privilege server-to-server Registration eligibility endpoint/token strategy for Attendance. Do not bypass ownership checks on the student-facing GET endpoint. Never trust a client-supplied eligibility result.
- Agree how attendance reads are authorized for staff, students, and Jaden's Feedback service.
- Confirm whether signup rechecks event publication and define the cancellation/check-in race semantics; remote checks alone cannot guarantee a distributed transaction.
- Confirm claim name/format and issuer configuration for proposed permissions. The chosen provider must actually issue the permissions the APIs enforce. Supabase Auth with Google/Microsoft is the recorded direction, not evidence of configured scopes.
- Client: React; resource owner: signed-in user; authorization server: configured identity provider; resource servers: the two APIs. Verify PKCE flow and provider/token compatibility. Record authority, issuer, audience, signing-key source, and policy mapping without secrets.
- Confirm staff event/club ownership rules and shared React login/router ownership with teammates.
