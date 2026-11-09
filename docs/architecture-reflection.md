# Milestone 3 — Architecture & Reflection

**Team:** Dylan, Felipe, Jaden (Mayoff)  
**Date:** November 2026

---

## 1. Layered Architecture

### Why Clean Layers?

Both of Jaden's services follow the same four-layer pattern mandated by the project:

```
*.Domain  ──►  *.Data  ──►  *.Api  ──►  *.Client
(pure C#)    (EF Core)   (HTTP + app)   (React/TS)
```

Each layer has a single dependency direction; no layer ever references one above it. This matters because:

- **Testability.** Domain logic can be unit-tested with zero infrastructure — no database, no HTTP server. `FeedbackSubmission` and `VenueBooking` are plain objects that throw on bad input. We can run hundreds of domain tests instantly.
- **Swappable persistence.** Both services have `InMemoryRepository` and `EfRepository` implementations behind the same `IRepository` interface. Flipping `Venues:UseInMemory: true` in `appsettings.Development.json` switches the entire persistence layer with one line. No production code changes.
- **Isolated schema ownership.** `Venues.Data` defaults to the `venues` Postgres schema; `Feedback.Data` defaults to `feedback`. There are no cross-service foreign keys. This means services can be deployed, migrated, and scaled independently.

The same pattern holds for all six services across the team, so anyone reading one service's code can immediately orient themselves in another's.

### Domain Layer Decisions

The Domain layer enforces business invariants before any database interaction:

| Invariant | Enforcement |
|---|---|
| Booking cannot overlap an existing active booking for the same room | `VenueBooking.OverlapsWith()` — strict `<`/`>` so back-to-back is allowed |
| Room must have enough capacity | `Room.CanAccommodate(expectedAttendees)` |
| Feedback rating must be 1–5 | `FeedbackSubmission` constructor throws `FeedbackDomainException` |
| Feedback comment max 1000 chars; whitespace-only → null | Normalised in constructor |
| One feedback submission per attendance record | `IFeedbackRepository.TryAddAsync` returns `false` on duplicate; unique DB index enforces at the data layer too |

Keeping these in the Domain means the API layer cannot accidentally skip them — the entity won't construct.

### Data Layer Decisions

- **EF Core 9.0.4 + Npgsql** for PostgreSQL (Supabase). Configurations are in separate `IEntityTypeConfiguration<T>` classes, keeping `DbContext` clean.
- **Serializable transaction in `TryReserveAsync`** (Venue Booking): the overlap check and insert happen inside one `SERIALIZABLE` transaction. This prevents two concurrent requests from both passing the overlap check before either commits.
- **Unique index on `attendance_id`** (Feedback): database-level enforcement of one-submission-per-attendance, complementing the application-level check.

### API Layer Decisions

Both services use **.NET 10 Minimal APIs** (no controllers). This keeps endpoint definitions concise and forces thin handlers — business logic stays in service classes, not endpoint lambdas.

**Authorization policies:**

| Policy | Venue Booking | Feedback |
|---|---|---|
| `OrganizerWrite` | POST /venue-bookings, POST /venue-bookings/{id}/cancel | — |
| `AuthenticatedRead` | GET /rooms, GET /venue-bookings/{id} | GET /feedback/{id} |
| `StudentSubmit` | — | POST /feedback |
| Public | — | GET /events/{id}/feedback-summary |

JWT Bearer tokens come from Supabase Auth. The `user_role` claim in the token determines which policy a request satisfies. Authority and audience are configurable via `Auth:Authority` / `Auth:Audience` (never hardcoded).

**Attendance verification (Feedback):** `FeedbackService` optionally calls the Attendance API over HTTP to confirm the submitter actually attended the event. If `ATTENDANCE_API_URL` is not set (development), the check is skipped. If it is set but the service is unreachable, the endpoint returns 503 — a deliberate choice to fail closed rather than accept submissions that can't be verified.

### Frontend Decisions

Both clients are **React 18 + TypeScript + Vite** with `@supabase/supabase-js` for authentication. Key decisions:

- **Magic-link (email OTP)** as the primary sign-in method, with OAuth buttons present for future configuration. Magic link works immediately without OAuth client IDs.
- **Venues.Client (port 5173):** All pages require sign-in. Rooms page → booking form → booking detail with cancel button.
- **Feedback.Client (port 5174):** Summary page is public (no login required, matching the API's `AllowAnonymous` endpoint). Submit page requires sign-in.
- **`.env.example` checked in; `.env.local` git-ignored.** The Supabase anon key (safe for client use) is configured via `VITE_SUPABASE_ANON_KEY`. The service-role key never appears in client code.

---

## 2. Work Division

| Service | Member | Branch | PR | Ports |
|---|---|---|---|---|
| Club Registry | Felipe | — | #23–#29 | 5101 (HTTP dev) |
| Event Planning | Felipe | — | #23–#29 | 5102 (HTTP dev) |
| Venue Booking | Jaden | `jaden/venue-booking` | #5 | 5003 (HTTP) / 5103 (HTTPS) |
| Event Feedback | Jaden | `jaden/event-feedback` | #6 | 5006 (HTTP) / 5106 (HTTPS) |
| Registration | Dylan | — | — | 5104 (HTTP dev) |
| Attendance | Dylan | — | — | 5105 (HTTP dev) |

Each member owned their services end to end: domain entities, EF Core configurations, repository implementations, Minimal API endpoints, Swagger documentation, React client, and unit tests. The `Milestone3` branch acts as the integration point. No code goes directly to `main` without first landing there via reviewed PR.

---

## 3. AI Agent Acceleration & Manual Corrections

### How the agents helped

The `.github/agents/` files constrain each AI agent to its layer:

- `domain-dev.agent.md` — only allowed to touch `*.Domain`; refuses to reference EF Core or ASP.NET
- `data-persistence.agent.md` — only `*.Data`; no API layer references
- `api-service.agent.md` — only `*.Api`; thin endpoints, delegates to service classes
- `frontend-dev.agent.md` — only `*.Client`; HTTP-only communication with the API
- `testing.agent.md` — required auth coverage (401 on protected, 200 on public, 403 on wrong role)
- `code-review.agent.md` — read-only review pass, severity-ranked findings

The constraint files meant the AI never accidentally mixed layers (e.g., EF Core code ending up in the domain project). They also reduced the need to re-explain context in each session — the agent file carried the scope boundary, so "implement the repository" produced a correctly scoped result without further prompting.

### Where manual correction was needed

1. **Back-to-back booking logic.** The initial overlap check used `<=`/`>=` which incorrectly blocked back-to-back bookings (9–10 and 10–11 should both be allowed). Corrected manually to strict `<`/`>`: `start < EndsAt && end > StartsAt`.

2. **503 vs. 400 for attendance failure.** First draft returned 400 when the attendance service was unreachable. Corrected to 503 (service unavailable) — a 400 implies the client did something wrong; a 503 means a dependency is down.

3. **`TryAddAsync` returning bool vs. throwing.** Initial version threw an exception on duplicate. Changed to return `false` to match the idiomatic repository pattern and avoid exception-as-flow-control.

4. **`AllowAnonymous` on summary endpoint.** The JWT middleware initially blocked the summary endpoint. Added explicit `.AllowAnonymous()` on the `GET /events/{eventId}/feedback-summary` endpoint group.

5. **Auth configuration gaps.** Agents generated plausible-looking JWT validation code missing `MapInboundClaims=false`, `IncludeErrorDetails=false`, and unconditional `RequireHttpsMetadata=true`. Caught during Gate 2 review, not by the agents themselves. Security-sensitive configuration needs to be reviewed against a checklist by a human.

6. **Secret management.** Auto-generated code initially had placeholder connection strings in `appsettings.json`. Moved all credentials to `dotnet user-secrets` for local development; production values go in Supabase environment variables.

---

## 4. Human Validation Gate Effectiveness

Each PR includes a **Human Validation Gate** checklist that a peer reviewer must work through before approving.

**What it caught:**
- Reminded reviewers to actually run the in-memory mode (`UseInMemory: true`) rather than assuming it worked
- Surfaced that the `StudentSubmit` policy needed to allow organizer and staff roles too (not just students) — an easy miss when reading the spec quickly
- Confirmed the public summary endpoint really returned 200 without a token (easy to assume, important to verify)
- Caught `ClubEvents.slnx` dropping teammates' projects during a merge conflict — without Gate 3 review, the solution file would have silently excluded three services

**Where it was less effective:**
- The gate is only as good as the reviewer's time investment. With tight deadlines, checklist items can become rubber-stamps. A future improvement would be GitHub Actions running `dotnet test` and asserting the 401/200 auth pattern on every PR automatically.
- Integration-level auth tests (with a real JWT from a live Supabase project) are deferred. The gap is documented in the testing notes.

**Overall verdict:** The gate is a lightweight but meaningful forcing function. It shifts "did you remember to test auth?" from a mental check to a documented sign-off, which is valuable in a team setting where reviewers aren't always deeply familiar with every service.

---

## 5. What Would Be Done Differently

**Set up Supabase earlier.** Not having a project during development meant auth tests were limited to `WebApplicationFactory` with fake tokens. Real integration tests with a live JWT would have caught the `AllowAnonymous` omission immediately. The email rate-limit issue (Supabase free tier limits magic-link emails per hour) would also have been discovered earlier, not at demo time.

**Start with the full solution wired together.** Each service was developed independently and integration was deferred to the end. CORS configuration, proxy settings, and cross-service API addresses were not thought about until all six services were ready to run simultaneously. Next time, a single end-to-end path — one protected endpoint, one client page calling it, one test proving auth works — would be stood up on day one, and each member's service would slot into that scaffold.

**Keep track of the bigger picture when working with AI.** This was Jaden's first time using an AI coding assistant for a project of this size, and one of the unexpected challenges was losing track of where things stood overall. When working on a specific task with the AI — rewriting a login page, hardening auth config, resolving a merge conflict — it is easy to get deep into the details and lose sight of which branches have what, what has been pushed, and what still needs doing. The fix for next time: keep a short running checklist updated after every AI session, and deliberately zoom out at the start of each session to re-establish context before diving in. The AI is good at executing tasks; the developer still has to hold the map.

**GitHub Actions for the build/test smoke test.** A simple workflow that runs `dotnet build` and `dotnet test` on every PR would remove the manual "does it still compile?" step entirely and catch regressions before human review.

**Write commit messages yourself.** Many commits during this milestone were AI-generated with messages describing what changed but not why. The tradeoff decisions — why strict `<`/`>` instead of `<=`/`>=`, why `SERIALIZABLE` for the overlap check, why `false` instead of an exception — are what a future reviewer actually needs. Next time, commit messages would be written or at least edited by the developer who made the decision.

---

## 6. Current State and Remaining Work

All six backend services run independently with in-memory repositories and pass their automated test suites. Supabase auth integration has been verified for Venue Booking and Event Feedback (magic-link sign-in confirmed working, email visible in Supabase user list). Database schemas are in `database/venues/schema.sql`, `database/feedback/schema.sql`, and `database/registration-attendance/`.

Remaining integration work: CORS configuration for Venue and Feedback clients calling their APIs from separate frontend origins; consistent auth authority/audience wiring across all six APIs from a single Supabase project; the registration/attendance auth hook SQL (`database/registration-attendance/auth-hook.sql`); and service-to-service HTTP calls (Events → Clubs eligibility check, Feedback → Attendance verification) confirmed against a live environment. These do not affect individual service correctness but are needed before the full application functions as one system end to end.
