# Milestone 4 — Claude Code Context Handoff

This file is for Claude Code to read at the start of a Milestone 4 session so it can
get up to speed without a full verbal re-briefing.

---

## Project summary

**John Abbott Club Events** — a service-oriented campus events platform.
Six existing .NET 10 Minimal API services (a seventh, Profile, is new in M4) plus React/Vite/TypeScript
clients, all secured with Supabase Auth JWT bearer tokens.

**Team:** Dylan (Registration + Attendance), Felipe (Clubs + Events), Jaden (Venues + Feedback, Profile in M4)

**Integration branch:** `Milestone3`. All Milestone 3 work is merged here. `main` is not up to date and is not used.
**Milestone 4 branch:** `feature/milestone-4-security`, branched off `Milestone3`.
**PR host:** GitHub. The course defaults to Azure DevOps, but GitHub PRs are approved for this team.

---

## Milestone 4 scope and team split

Full split with tasks and acceptance criteria: [`docs/milestone-4-work-split.md`](milestone-4-work-split.md).
That file is the source of truth: each `M4-xx` item is one GitHub issue and each `M4-xx.y` task is a
sub-issue. Reference the issue number in commits and PRs (e.g. `Refs #45`).

| ID | Work item | Owner | Size |
|---|---|---|---|
| M4-01 | Contracts & security decisions (`docs/milestone-4-contracts.md`) — do first, all sign off | Jaden | S |
| M4-02 | Profile service: Domain, Data, Api + unit and integration tests | Jaden | L |
| M4-03 | Profile client page (sign in, upload, view, sign out) | Dylan | M |
| M4-04 | Cross-device E2E test (`tests/Profile.E2ETests`) + manual demo steps | Dylan | M |
| M4-05 | Threat model + configuration & secrets (`docs/threat-model.md`) | Dylan | M |
| M4-06 | Security audit of all services + authorization tests (`docs/security-audit.md`) | Felipe | M |
| M4-07 | Contract tests for the five service-to-service calls (Feedback → Attendance is Jaden's) | Felipe | M |
| M4-08 | GitHub Projects board + final milestone PR | Felipe | S |
| M4-09 | Authentication tests for each person's own services | Everyone | S each |

**Review rotation:** Felipe reviews Jaden · Jaden reviews Dylan · Dylan reviews Felipe.

---

## Profile service decisions (proposed — final version lives in M4-01)

- `Profile.Api` on `http://localhost:5107` / `https://localhost:7107` (both free).
- Routes: `GET /profiles/{userId}`, `PUT /profiles/{userId}/picture` (multipart, field `file`),
  `GET /profiles/{userId}/picture`.
- Policy `ProfileOwner`: authenticated **and** token `sub` equals `{userId}`, otherwise 403.
  Never trust an ID from the route, body or query on its own.
- Images: JPEG and PNG only, **2 MB max**. Declared content type, magic bytes and a header parse must
  all agree (rejects misleading content types and malformed files). Errors: 400 `invalid_image` /
  `unsupported_format`, 413 `file_too_large`, 503 `storage_unavailable`.
- Storage: private Supabase bucket `profile-pictures`, object key `{userId}/{guid}.{ext}`, accessed with
  the service-role key from the server only.
- Download is **proxied through the API** (`Cache-Control: private, no-store`). `pictureUrl` is the API
  route, never a Supabase Storage URL or signed link, and never contains a token.
- Persistence: `profile.profiles (user_id PK, picture_object_key, content_type, size_bytes, updated_at)`.
- Update order: upload new object → save profile row → delete old object. A failed upload or save leaves
  the saved profile unchanged.
- Storage goes behind `IProfileImageStore` with a Supabase implementation and an in-memory fake for tests.

Configuration keys for `Profile.Api/appsettings.json` (values empty in source):
```json
"Auth":     { "Authority": "", "Audience": "authenticated" },
"Supabase": { "Url": "", "ServiceRoleKey": "", "BucketName": "profile-pictures" },
"ConnectionStrings": { "ProfileDb": "" },
"Cors":     { "AllowedOrigins": [] }
```
`ServiceRoleKey` and `ConnectionStrings:ProfileDb` are secrets: `dotnet user-secrets` locally,
environment variables when deployed. Never in source or client code.

---

## Layered architecture (strict, enforced per service)

```
*.Domain  ──►  *.Data  ──►  *.Api  ──►  *.Client
(pure C#)    (EF Core)   (HTTP + app)   (React/TS)
```

Each layer references only the one directly below it. No skipping layers, no upward deps.
No cross-service database queries or foreign keys; use REST over HTTP between services.

**Solution file:** `ClubEvents.slnx` — lists every `.csproj` path.
**CRITICAL:** Whenever a new `.csproj` is added, it must also be added to `ClubEvents.slnx` or
the solution build breaks for everyone.

---

## Auth standard

The services don't all share one file. Venues and Feedback configure JWT bearer inline in `Program.cs`;
Clubs and Events use `src/<Service>.Api/Security/ApiSecurity.cs`; Registration and Attendance use
`src/<Service>.Api/Security/ServiceSecurity.cs`. All of them must validate issuer, audience, signature
and lifetime against the configured Supabase authority. New services copy the Venues pattern:

```csharp
builder.Services.AddAuthentication("Bearer")
    .AddJwtBearer("Bearer", options =>
    {
        options.MapInboundClaims      = false;
        options.IncludeErrorDetails   = false;
        options.RequireHttpsMetadata  = true;
        options.TokenValidationParameters = new()
        {
            ValidateIssuer           = true,
            ValidateAudience         = true,
            ValidateLifetime         = true,
            ValidateIssuerSigningKey = true,
            RequireSignedTokens      = true,
            RequireExpirationTime    = true,
            ClockSkew                = TimeSpan.FromSeconds(30),
            NameClaimType            = "sub",
            RoleClaimType            = "user_role",
        };
        // + authority/audience wired from config (see src/Venues.Api/Program.cs)
    });
```

Supabase must use asymmetric JWT signing keys (JWKS at `/auth/v1/.well-known/jwks.json`); the API
cannot verify tokens signed with the legacy shared HS256 secret.

### Named auth policies
Policy names differ per service (`OrganizerWrite`, `ClubsAdmin`, `EventsWrite`, `registration.manage`, …).
The full list of policies and every endpoint's policy is in `docs/milestone-4-contracts.md` §2.
New for M4: `ProfileOwner` → authenticated and `sub` equals the route `{userId}`.
Service-to-service calls forward the caller's bearer token (§3 of the same file).

### Security constraints (never violate these)
- **Never** put secrets, connection strings, or service-role keys in source control or client code.
- Clients use only the Supabase publishable/anon key. Existing clients name it differently:
  `ClubEvents.Client` uses `VITE_SUPABASE_PUBLISHABLE_KEY`; `ClubsEvents.Client`, `Venues.Client` and
  `Feedback.Client` use `VITE_SUPABASE_ANON_KEY`. The Profile client uses `VITE_SUPABASE_PUBLISHABLE_KEY`.
- The Supabase service-role key stays server-side only.
- Never put access tokens in profile data, image URLs, logs, or links.
- `RequireHttpsMetadata = true` — no HTTP metadata in production.

---

## Testing pattern

### TestJwtFactory (self-signed RSA key — no live Supabase needed)
Canonical copies: `tests/Venues.UnitTests/TestJwtFactory.cs` and
`tests/Venues.UnitTests/AuthenticatedWebApplicationFactory.cs` (also in `tests/Feedback.UnitTests/`).
Copy them into new test projects. The factory mints valid signed JWTs and untrusted-key tokens for
negative auth tests. Extend it for expired, wrong-issuer and wrong-audience tokens (M4-09).

### Test projects for Profile
`tests/Profile.UnitTests` (domain), `tests/Profile.IntegrationTests` (API + persistence),
`tests/Profile.E2ETests` (cross-device journey). Add each to `ClubEvents.slnx`.

### Required coverage (see the assignment table)
- **Unit:** domain validation (bad input rejected, invariants enforced).
- **Integration:** status codes, response contracts, persistence round-trips, 401/403 enforcement.
- **Authentication:** missing, malformed, expired, wrong-issuer, wrong-audience → 401; valid → accepted.
- **Authorization:** wrong role → 403; changing the ID can't read or modify another user's profile.
- **Upload:** allowed images succeed; unsupported format, misleading content type, malformed image and
  oversized file are rejected **without changing the saved profile**.
- **Contract:** service-to-service shapes match; dependency down / invalid data → expected error.
- **Cross-device E2E:** Device A uploads → Device B signs in with its own token → sees the update.
  Never copy Device A's token to Device B.
- **Failures:** dependency failures don't leak credentials or storage details and leave data consistent.
- Tests are deterministic: test doubles for the identity provider and object storage.

---

## Existing clients

| Client | Location | Covers |
|--------|----------|--------|
| `ClubEvents.Client` | `src/ClubEvents.Client` | Registration + Attendance (Dylan) |
| `ClubsEvents.Client` | `src/ClubsEvents.Client` | Clubs + Events (Felipe) |
| `Venues.Client` | `src/Venues.Client` | Venue booking (Jaden) |
| `Feedback.Client` | `src/Feedback.Client` | Event feedback (Jaden) |

For M4, a minimal `Profile.Client` page (or a profile tab in an existing client) demonstrates the
cross-device flow (M4-03).

---

## Agent workflow (R-PIV)

Follow `.github/copilot-instructions.md`, `.github/agents/rpiv-orchestrator.agent.md` and the skills in
`.github/skills/`:

1. **Research** (`research.md`): read the issue and the affected code; restate the problem.
2. **Plan** (`plan.md`): files to change, logic, verification steps. Post the plan on the issue and get
   human approval before writing code.
3. **Implement** (`implement.md`): small slices (repositories → services → endpoints → tests), with a
   stop for approval and `dotnet build` after each slice. Use the layer agents: `domain-dev`,
   `data-persistence`, `api-service`, `frontend-dev`, `testing`.
4. **Validate** (`validate.md`, `testing.md`): `dotnet build` + `dotnet test`, report pass/fail/skip
   counts honestly, review the diff, open the PR, and record a review pass (`code-review` agent) with
   each finding marked Fixed or Deferred.

The GitHub MCP server may be unavailable in Claude Code sessions, and the `gh` CLI is not installed on
Jaden's machine. If neither works, Claude drafts issue text, plan comments, PR descriptions and review
records as markdown for a human to post.

---

## Git workflow

```bash
# Milestone branch (created once, by one person)
git fetch origin
git switch -c feature/milestone-4-security origin/Milestone3
git push -u origin feature/milestone-4-security

# Personal branches, from the milestone branch
git switch -c jaden/profile-service origin/feature/milestone-4-security
```

- Personal PRs target `feature/milestone-4-security`. The final milestone PR targets `Milestone3`.
- A different team member reviews each implementation PR before merge.
- Don't push directly to `feature/milestone-4-security` or `Milestone3`. Keep branches after merge.
- Link commits and PRs to their board items.
- Commits are authored by the team member (their git identity), not by "Claude". AI co-author
  trailers are fine; the person must review and validate AI-assisted work themselves.

---

## Key files to read for more context

- `docs/milestone-4-work-split.md` — owners, dependencies, acceptance criteria
- `docs/architecture-reflection.md` — team retrospective on M3 architecture decisions
- `src/Venues.Api/Program.cs` — canonical auth + minimal API pattern
- `tests/Venues.UnitTests/` — canonical test structure (factory, auth factory, unit + integration tests)
- `ClubEvents.slnx` — solution file (update when adding projects)
- `README.md` — service endpoint reference and quick-start
