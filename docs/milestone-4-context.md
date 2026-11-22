# Milestone 4 — Claude Code Context Handoff

This file is for Claude Code to read at the start of a Milestone 4 session so it can
get up to speed without a full verbal re-briefing.

---

## Project summary

**John Abbott Club Events** — a service-oriented campus events platform.
Six independently deployable .NET 10 Minimal API services + React/Vite/TypeScript clients,
all secured with Supabase Auth JWT Bearer tokens.

**Team:** Dylan (Registration + Attendance), Felipe (Clubs + Events), Jaden (Venues + Feedback)

**Integration branch:** `Milestone3` — all Milestone 3 work is complete and merged here.
**Milestone 4 branch to create:** `feature/milestone-4-security` branched off `Milestone3`.

---

## Layered architecture (strict, enforced per service)

```
*.Domain  ──►  *.Data  ──►  *.Api  ──►  *.Client
(pure C#)    (EF Core)   (HTTP + app)   (React/TS)
```

Each layer references only the one directly below it. No skipping layers, no upward deps.
Every service follows this pattern: `Venues`, `Feedback`, `Registration`, `Attendance`, `Clubs`, `Events`.

**Solution file:** `ClubEvents.slnx` — lists every `.csproj` path.
**CRITICAL:** Whenever a new `.csproj` is added, it must also be added to `ClubEvents.slnx` or
the solution build breaks for everyone.

---

## Auth standard (all services use this exact pattern)

### `appsettings.json` config keys
```json
"Auth": {
  "Authority": "",   // Set via environment: https://<project>.supabase.co/auth/v1
  "Audience":  ""    // Set via environment: "authenticated"
}
```

### JWT Bearer setup (copy from any existing `Program.cs`)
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
        // + authority/audience wired from config (see Venues.Api/Program.cs for full pattern)
    });
```

### Named auth policies
- `OrganizerWrite` → `user_role` must be `organizer` or `staff`
- `AuthenticatedRead` → any authenticated user
- `StudentSubmit` → `user_role` must be `student`, `organizer`, or `staff`
- New services: define policies that fit their operation (e.g. `ProfileWrite` = authenticated user only)

### Security constraints (never violate these)
- **Never** embed secrets, connection strings, or service-role keys in source control or client code
- Use only the Supabase **anon key** (`VITE_SUPABASE_PUBLISHABLE_KEY`) on the client
- The Supabase **service-role key** stays server-side only (environment variable / secret store)
- `RequireHttpsMetadata = true` always — no HTTP in production

---

## Testing pattern

### TestJwtFactory (self-signed RSA key — no live Supabase needed)
See `tests/Venues.UnitTests/TestJwtFactory.cs` for the canonical implementation.
Copy this into each new test project. It mints valid signed JWTs and also untrusted-key tokens
for negative auth tests.

### WebApplicationFactory
See `tests/Venues.UnitTests/AuthenticatedWebApplicationFactory.cs`.
Replaces JWT validation with the test RSA key so integration tests work offline.

### Test coverage required per service
- **Unit tests:** domain validation rules (bad input rejected, invariants enforced)
- **Integration tests:** API status codes, auth enforcement (401 without token, 403 wrong role),
  response contracts, persistence round-trips
- **Contract tests:** service-to-service request/response compatibility
- **E2E test (Profile service):** Device A uploads picture → Device B independently signs in and retrieves it

---

## Milestone 4 scope

### What's new in M4 (not in M3)
1. **Profile service** — new service: `Profile.Domain` + `Profile.Data` + `Profile.Api`
   - Upload profile picture: validate JPEG/PNG only, enforce size limit (e.g. 5 MB max)
   - Store image in **Supabase Storage** using the service-role key (server-side)
   - Retrieve profile: return current picture URL — URL must be behind auth, not public
   - See milestone assignment: the cross-device demo is the centerpiece
2. **Threat model document** — `docs/threat-model.md`
3. **Security audit** of all existing services (authorization policy coverage)
4. Required tests (see assignment for full table)

### Team split
| Owner  | Responsibility |
|--------|---------------|
| Jaden  | Profile service (upload + retrieval) + E2E cross-device test |
| Dylan  | Threat model doc + contract tests |
| Felipe | Security audit of Clubs/Events + authorization tests (wrong role denied, other-user blocked) |

---

## Supabase Storage (server-side only)

The Profile API will use the Supabase service-role key to call the Storage API.
Install `Supabase` NuGet package or use `HttpClient` to call the Storage REST API directly.
Never return a permanent public URL — generate a signed URL with short expiry (e.g. 1 hour)
or proxy the download through the API endpoint itself so auth is enforced.

Configuration keys to add to `Profile.Api/appsettings.json`:
```json
"Supabase": {
  "Url":            "",   // env var: https://<project>.supabase.co
  "ServiceRoleKey": "",   // env var: SECRET — never commit
  "BucketName":     ""    // env var: e.g. "profile-pictures"
}
```

---

## Existing clients

| Client | Location | Covers |
|--------|----------|--------|
| `ClubEvents.Client` | `src/ClubEvents.Client` | Registration + Attendance (unified, Dylan's work) |
| `Clubs` + `Events` client | `src/ClubsEvents.Client` | Felipe's services |
| `Venues.Client` | `src/Venues.Client` | Jaden's venue booking |
| `Feedback.Client` | `src/Feedback.Client` | Jaden's event feedback |

For M4, a minimal `Profile.Client` page (or adding a profile tab to an existing client) is
sufficient to demonstrate the cross-device flow.

---

## Git workflow

```bash
# Start M4 work
git checkout Milestone3
git pull origin Milestone3
git switch -c feature/milestone-4-security
git push -u origin feature/milestone-4-security

# Feature branches (one per person, branched from the M4 branch)
git switch -c jaden/profile-service
```

PRs target `feature/milestone-4-security` (not `Milestone3` directly).
A different team member must review each implementation PR before merge.
Link commits to work items. Do not push directly to the integration branch.

---

## Key files to read for more context

- `docs/architecture-reflection.md` — full team retrospective on M3 architecture decisions
- `src/Venues.Api/Program.cs` — canonical auth + minimal API pattern
- `tests/Venues.UnitTests/` — canonical test structure (factory, auth factory, unit + integration tests)
- `ClubEvents.slnx` — solution file (update when adding projects)
- `README.md` — service endpoint reference and quick-start
