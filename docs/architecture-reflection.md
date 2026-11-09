# Milestone 3: Architecture & Reflection

**Team:** Dylan, Felipe, Jaden (Mayoff)  
**Branch:** `Milestone3`  
**Date:** November 2026

---

## 1. Architecture Decisions

### Layered structure

Every service follows the same four-layer layout: `.Domain` → `.Data` → `.Api` → `.Client`. Dependencies only flow one way — a Domain project has no reference to EF Core or HTTP types, a Data project has no reference to ASP.NET middleware, and so on. This kept each layer independently testable and made it possible for three people to work in parallel without constantly stepping on each other's code.

Each service is an independently runnable host. There is no shared runtime between Clubs, Events, Venues, Feedback, Registration, and Attendance — they are six separate processes that happen to live in one solution file (`ClubEvents.slnx`).

### Repository pattern and in-memory mode

All six services implement the repository pattern. Each `.Data` project contains both an EF Core implementation backed by Supabase PostgreSQL and an `InMemory` implementation backed by a plain `List<T>` or `Dictionary<Guid, T>`. A configuration flag (`Venues:UseInMemory`, `Feedback:UseInMemory`, etc.) switches between them at startup. This made local development and automated testing work without a live database connection.

Jaden's services add specific data integrity guards:

- **Serializable transaction in `TryReserveAsync`** (Venue Booking): the overlap check and insert happen inside one `SERIALIZABLE` transaction, preventing two concurrent requests from both passing the overlap check before either commits.
- **Unique index on `attendance_id`** (Feedback): database-level enforcement of one-submission-per-attendance, complementing the application-level check in `TryAddAsync`.

The Domain layer enforces business invariants before any database interaction — booking overlaps, room capacity, feedback rating bounds (1–5), comment length (max 1,000 chars). Keeping these in the Domain means the API layer cannot accidentally skip them: the entity won't construct if invariants are violated.

### Authentication

Authentication uses ASP.NET Core's JWT bearer handler against Supabase Auth. The token format, claim names, and validation parameters are consistent across all six services: `MapInboundClaims=false`, `NameClaimType="sub"`, `RoleClaimType="user_role"`, `RequireSignedTokens=true`, `RequireExpirationTime=true`. Named authorization policies (`OrganizerWrite`, `AuthenticatedRead`, `StudentSubmit`, `OrganizerOnly`) enforce least-privilege per endpoint. Authority and audience come from configuration, never from hardcoded strings. Local development uses `dotnet user-secrets`; production uses environment variables. No secrets were committed to the repository.

The interactive clients use Supabase's magic-link (email OTP) flow as the primary sign-in method. The Clubs/Events client was built for Google/Microsoft PKCE but requires those providers to be configured in the Supabase dashboard before they work in a live environment.

### Test infrastructure

Each service's unit test project uses `WebApplicationFactory<Program>` with the in-memory repository substituted via `ConfigureServices`. A `TestJwtFactory` mints RSA-signed JWTs, and `AuthenticatedWebApplicationFactory` overrides `JwtBearerOptions` to trust only that test key. Every auth scenario — no token, garbage token, wrong issuer, missing claim, correct claim, public endpoint — is covered in automated tests with no live identity provider needed.

---

## 2. Work Division

| Service | Member | Ports |
|---|---|---|
| Club Registry | Felipe | 5101 (HTTP dev) |
| Event Planning | Felipe | 5102 (HTTP dev) |
| Venue Booking | Jaden | 5003 (HTTP dev) / 5103 (HTTPS) |
| Event Feedback | Jaden | 5006 (HTTP dev) / 5106 (HTTPS) |
| Registration | Dylan | 5104 (HTTP dev) |
| Attendance | Dylan | 5105 (HTTP dev) |

Each member owned their services end to end: domain entities, EF Core configurations, repository implementations, Minimal API endpoints, Swagger documentation, React client, and unit tests. Contract boundaries (request/response DTOs, port numbers, auth policy names) were agreed before parallel development started, so each person could implement independently. The `Milestone3` branch acts as the integration point; no code goes directly to `main` without first landing there via reviewed PR.

---

## 3. AI Agent Acceleration and Manual Corrections

The team used repository-level AI agents (`domain-dev.agent.md`, `data-persistence.agent.md`, `testing.agent.md`, `code-review.agent.md`) to accelerate development. These worked well for generating boilerplate-heavy files like EF Core entity configurations, repository implementations, and test scaffolding that follow predictable patterns.

Manual correction was regularly needed in a few areas:

**Auth configuration** was the most common source of agent errors. The agents would generate plausible-looking JWT validation code that was missing critical parameters (`MapInboundClaims=false`, `IncludeErrorDetails=false`, `RequireHttpsMetadata=true` unconditionally). These were caught during human gate review, not by the agents themselves. Security-sensitive configuration needs to be reviewed against a checklist by a human, not trusted to AI generation alone.

**Business logic edge cases** required developer judgment. The initial overlap check used `<=`/`>=` which incorrectly blocked back-to-back bookings (9–10 and 10–11 should both be allowed). Corrected to strict `<`/`>`: `start < EndsAt && end > StartsAt`. An early version also threw an exception on duplicate feedback submissions instead of returning `false` from `TryAddAsync` — changed to avoid exception-as-flow-control.

**Scope creep in early iterations** was a problem for the Feedback service. The agent tried to wire up PostgreSQL TLS verification, database permissions, and a production connection before there was even a working endpoint. This generated several documents that became stale when the scope was narrowed back to a local demonstration. The fix was to define the smallest demonstrable outcome first and add complexity only after the base case was proven.

**Git tooling friction** appeared repeatedly. Branch names with slashes (`jaden/venue-booking`, `jaden/event-feedback`) caused the remote tracking refs to get stuck at old commit SHAs, requiring the correct SHA to be written directly to `.git/refs/remotes/origin/` after each push. Minor, but recurring.

---

## 4. Human Validation Gate Effectiveness

The three-gate process (plan review, post-implementation check, pre-merge peer review) was effective at catching the right kinds of issues:

**Gate 1** (plan review) caught scope problems before any code was written. When an agent plan included database TLS verification for a demo that only needed sample data, Gate 1 stopped it before any stale code was produced.

**Gate 2** (post-implementation) caught auth configuration gaps — missing `MapInboundClaims=false`, missing `IncludeErrorDetails=false`. Running `dotnet test` at this gate confirmed the test suite was actually green. It also reminded reviewers to verify the public summary endpoint returned 200 without a token (easy to assume, important to confirm).

**Gate 3** (pre-merge peer review) caught merge conflicts in `ClubEvents.slnx` and the agent files before they were merged into `Milestone3`. Without this gate the solution file would have dropped teammates' projects from the solution.

The gates slowed individual velocity but prevented compounding errors. The cost of fixing a missed auth parameter after merging would have been higher than fixing it at Gate 2. That said, the gate is only as good as the reviewer's time investment; under tight deadlines, checklist items can become rubber-stamps. A future improvement would be adding a GitHub Actions workflow that runs `dotnet test` and asserts the 401/403/200 auth pattern on every PR.

---

## 5. What Would Be Done Differently

**Start with the full solution wired together.** Each service was developed independently and integration was left until the end. That meant CORS headers, proxy configuration, and cross-service API addresses were not thought about until all six services were ready to run together. Next time, a single end-to-end path — one protected endpoint, one client page calling it, one test proving auth works — would be stood up on day one, and each member's service would slot into that proven scaffold.

**Define "done" as a runnable demo, not just passing tests.** Tests all passing is a necessary condition but not sufficient. Simply starting all six services does not produce a fully working combined demo — CORS wiring for the Venue and Feedback clients, consistent auth configuration across all APIs, and service-to-service addresses all still need integration work. That integration should have been a tracked work item from the start, not a post-merge discovery.

**Keep track of the bigger picture when working with AI.** This was Jaden's first time using an AI coding assistant for a project of this size, and one of the unexpected challenges was losing track of where things stood overall. When working on a specific task with the AI — rewriting a login page, hardening auth config, resolving a merge conflict — it is easy to get deep into the details and lose sight of which branches have what, what has been pushed, and what still needs to be done. The fix would be to keep a short running checklist updated after every AI session, and to deliberately zoom out at the start of each session to re-establish context before diving in. The AI is good at executing tasks; the developer still has to hold the map.

**Write commit messages yourself.** Many commits during this milestone were AI-generated with messages that described what changed but not why. The tradeoff decisions — why `false` instead of an exception, why `SERIALIZABLE` for the overlap check — are the useful thing to record for a future reviewer. Next time, commit messages would be written or at least edited by the developer who made the decision.

**Set up Supabase earlier.** Not having a live project during development meant auth tests were limited to `WebApplicationFactory` with fake tokens. Real integration tests with a live JWT would have caught auth configuration gaps earlier, and there would be no end-of-milestone scramble to verify sign-in actually works.

---

## 6. Current State and Remaining Work

All six backend services run independently with in-memory repositories and pass their automated test suites. Supabase auth integration has been verified for the Venue Booking and Event Feedback clients (magic-link sign-in confirmed working). Database schemas are in `database/venues/schema.sql`, `database/feedback/schema.sql`, and `database/registration-attendance/`.

Remaining integration work: CORS configuration for Venue and Feedback clients calling their APIs from separate frontend origins; consistent auth authority/audience wiring across all six APIs from a single Supabase project; the registration/attendance auth hook SQL (`database/registration-attendance/auth-hook.sql`); and service-to-service HTTP calls (Events → Clubs eligibility check) verified against a live environment. These do not affect individual service correctness but are needed before the full application functions as one system.
