# Milestone 5 — Aspire, Containers & Azure: Work Plan

## ⚠️ Before starting any work on this milestone

**PR #101 (`jaden/m4-client-redesign`) must be merged into `feature/milestone-4-security` first.**
Once that merge lands, rebase or merge `feature/milestone-5-aspire-azure` onto the updated
`feature/milestone-4-security` before writing any code. Skipping this step will cause painful
conflicts later when the client changes collide with Aspire wiring.

---

## Branch

`feature/milestone-5-aspire-azure` — branched from `feature/milestone-4-security`

Open a GitHub PR targeting `Milestone3` (or the team's integration branch) once work is complete.
The assignment refers to Azure DevOps but the team uses GitHub, same as every prior milestone.

---

## Service inventory

The solution already has the right layered structure from Milestone 3/4.
Seven services, each with Domain / Data / Api projects:

| Service | Api project |
|---|---|
| Clubs | `src/Clubs.Api` |
| Events | `src/Events.Api` |
| Attendance | `src/Attendance.Api` |
| Registration | `src/Registration.Api` |
| Feedback | `src/Feedback.Api` |
| Profile | `src/Profile.Api` |
| Venues | `src/Venues.Api` |

Plus the React/Vite frontend: `src/ClubEvents.Client`

---

## Work items

### M5-01 · Add `ServiceDefaults` project and wire all seven services
**Owner: Dylan**

The `ServiceDefaults` project is Aspire boilerplate — it adds OpenTelemetry, health checks, and
resilience to every service with a single `AddServiceDefaults()` call.

**What to do:**
1. Run `dotnet new aspire-servicedefaults -o src/ServiceDefaults` from the solution root
   (requires .NET Aspire workload: `dotnet workload install aspire`)
2. Add `src/ServiceDefaults/ServiceDefaults.csproj` to `ClubEvents.slnx`
3. In each of the seven `*.Api` projects:
   - Add a project reference to `src/ServiceDefaults`
   - In `Program.cs`, add `builder.AddServiceDefaults();` right after `var builder = ...`
   - After `var app = builder.Build();`, add `app.MapDefaultEndpoints();`
4. Confirm each service still builds and its integration tests still pass with `dotnet test`
5. Confirm each service returns a healthy response from `GET /health` and `GET /alive`

**Acceptance criteria:**
- `dotnet build` passes for the full solution
- All existing tests still pass
- `GET /health` returns 200 on each of the 7 services when started standalone with `dotnet run`

---

### M5-02 · Add `Contracts` project (shared DTOs)
**Owner: Jaden**

A shared `Contracts` project holds DTOs and event contracts that cross service boundaries.
Services reference `Contracts`; they never reference each other's project directly.

**What to do:**
1. Create `src/Contracts/Contracts.csproj` targeting `net10.0` (plain class library, no Aspire deps)
2. Add it to `ClubEvents.slnx`
3. Identify any DTOs currently duplicated across services or referenced across service boundaries —
   move them into `Contracts` and add a project reference from the affected `*.Api` or `*.Domain`
   projects (Domain → Contracts is fine; Data and Api → Contracts is fine)
4. If no cross-service DTOs exist yet, the project still needs to exist and be referenced by AppHost
   (it documents the boundary pattern for the grader)

**Acceptance criteria:**
- `Contracts.csproj` exists and builds
- No service project references another service's Domain/Data/Api project
- `dotnet build` passes for the full solution

---

### M5-03 · Add `AppHost` project and compose all services
**Owner: Felipe**

The AppHost is the heart of Aspire — it starts all 7 services, their Postgres databases, and the
frontend together as one local developer experience with a single `aspire run`.

**What to do:**
1. Run `dotnet new aspire-apphost -o src/AppHost` from the solution root
2. Add `Aspire.Hosting.Dotnet` to the AppHost: `aspire add Aspire.Hosting.Dotnet`
3. Register each service with `AddDotnetProject` (NOT the generic `AddProject<T>` — that's obsolete
   in Aspire 17 and emits ASPIRE012 warning):
   ```csharp
   var clubsDb = builder.AddPostgres("clubs-db").AddDatabase("clubs");
   var clubs = builder.AddDotnetProject("clubs", "../Clubs.Api/Clubs.Api.csproj")
       .WithReference(clubsDb);
   // repeat for all 7 services
   ```
4. Wire each service's database with `.WithReference(db)` and add `.WithPersistence()` on the
   Postgres resource so data survives a restart
5. Register the React frontend:
   ```csharp
   builder.AddNpmApp("client", "../ClubEvents.Client", "dev")
       .WithReference(clubs)  // add references for all services the client calls
       .WithHttpEndpoint(port: 5173, env: "VITE_PORT");
   ```
6. Use service discovery (`https+http://clubs`) in each service's config instead of hard-coded
   `localhost` ports for any service-to-service calls
7. Add `AppHost` to `ClubEvents.slnx`
8. Run `aspire run` and confirm the Aspire dashboard shows all resources healthy
9. Start one service standalone (`dotnet run --project src/Clubs.Api`) and confirm it still works
   without the AppHost (proving AppHost is an orchestrator, not a runtime dependency)

**Acceptance criteria:**
- `aspire run` starts all 7 services + 7 databases + frontend, all healthy in the dashboard
- Dashboard screenshot saved to `docs/evidence/m5-aspire-dashboard.png`
- One service confirmed running standalone

---

### M5-04 · Azure Container Apps deployment + evidence
**Owner: Dylan**

Deploy the composed application to Azure so every service runs in the cloud with a real HTTPS URL.

**What to do:**
1. Confirm an Azure subscription is active (portal.azure.com with your school Microsoft account —
   Azure for Students gives $100 free credit, no credit card needed)
2. From the AppHost project directory, add the Azure Container Apps integration:
   `aspire add azure-appcontainers`
3. In `AppHost/Program.cs`, declare the environment:
   ```csharp
   var env = builder.AddAzureContainerAppEnvironment("aca-env");
   ```
   Then add `.InContainerAppEnvironment(env)` to each service resource
4. Configure external ingress only for the client and any APIs the demo needs publicly;
   internal services should not be publicly reachable
5. Deploy: `aspire deploy` (or `azd up` if the team has Azure Developer CLI — document which one)
6. Collect and commit the following evidence to `docs/evidence/`:
   - `deployment-output.txt` — the full terminal output of `aspire deploy`
   - `azure-resources.png` — screenshot of the resource group in portal.azure.com
   - `container-registry.png` — screenshot of the container registry showing pushed images
   - `public-urls.md` — the HTTPS URLs for the client and each public-facing API
7. After the demo/grading: run `aspire destroy` (or delete the resource group) to avoid charges

**Acceptance criteria:**
- Every deployed service reports healthy in Azure
- Public HTTPS URLs respond from a fresh browser session
- No secrets, connection strings, or subscription IDs are committed to source control
- Evidence files committed to `docs/evidence/`

---

### M5-05 · Configuration and secrets — environment-aware setup
**Owner: Jaden**

Ensure no production credentials are committed and that the right values reach each environment
(local dev vs Azure).

**What to do:**
1. Local development:
   - Each service uses `dotnet user-secrets` for Supabase URLs, JWT settings, and DB connection
     strings that differ per developer
   - `appsettings.Development.json` may contain non-sensitive dev defaults (InMemory DB, local
     Supabase project URL) but never production values
2. Azure:
   - Connection strings and Supabase service-role key are supplied as Container App secrets or
     parameters at deploy time — never baked into the image or committed
   - The AppHost passes these as environment variables or Aspire parameters:
     ```csharp
     var supabaseKey = builder.AddParameter("supabase-service-key", secret: true);
     myService.WithEnvironment("Supabase__ServiceKey", supabaseKey);
     ```
3. Audit all `appsettings*.json` files across all 7 services — verify no JWT signing keys,
   Supabase service-role keys, or real connection strings are present
4. Update `.gitignore` to include `appsettings.*.Local.json` if not already there
5. Document the required environment variables / secrets in `docs/configuration.md`

**Acceptance criteria:**
- `git log --all -S "supabase" -- "*.json"` returns nothing with real credentials
- Each service reads its DB connection string from environment / user secrets, not a committed file
- `docs/configuration.md` lists every required secret and where to set it per environment

---

### M5-06 · Update README and architecture diagram
**Owner: Felipe**

The README and architecture diagram must reflect the new Aspire + container + Azure structure.

**What to do:**
1. Update `README.md`:
   - Replace "how to run" with `aspire run` as the primary local dev command
   - Add a "standalone service" section showing `dotnet run --project src/ServiceName.Api`
   - Add an "Azure deployment" section referencing `docs/evidence/public-urls.md`
   - Update the project layout section to include `AppHost`, `ServiceDefaults`, `Contracts`
2. Update (or create) the architecture diagram at `docs/architecture.md` or as an image:
   - Show all 7 services as separate containers
   - Show the Postgres database per service
   - Show the React frontend
   - Show Azure Container Apps as the deployment target with the Container Registry
   - Label which service owns which capability (matches Milestone 1 boundaries)
3. Add a teardown note: `aspire destroy` or delete the Azure resource group

**Acceptance criteria:**
- A new developer can clone the repo and run the full system with the instructions in README
- Architecture diagram clearly shows service boundaries, databases, and the Azure deployment

---

---

### M5-07 · Profile picture — dimension limit (issue #97)
**Owner: Dylan**

Peer review (McGillPortal) confirmed that `ProfileImageValidator` reads PNG/JPEG dimensions from
the header but only rejects zero values. Files under 2 MB with arbitrarily large declared
dimensions are accepted and stored.

**What to do:**
1. Add `MaxWidth` and `MaxHeight` (or a single `MaxDimension`) constant to `ProfileImageRules`
2. Update `ProfileImageValidator.ReadPng` and `ReadJpeg` to reject images whose declared
   dimensions exceed the limit — return a validation failure before writing to storage
3. Update the threat model to document the dimension limit
4. Add unit tests: image within limit → accepted; image over limit → rejected, profile unchanged
5. Add integration tests covering both results
6. Close issue #97 in the PR description

**Acceptance criteria:**
- Max dimension defined in `ProfileImageRules` and documented in threat model
- Image within limit stores and returns correctly
- Image over limit returns 4xx and leaves the profile picture unchanged
- Unit + integration tests cover both paths

---

### M5-08 · Profile picture — upload rate limit (issue #98)
**Owner: Jaden**

Peer review confirmed no per-user upload rate limiter is registered in `Profile.Api`. An
authenticated user can upload pictures at an unlimited rate.

**What to do:**
1. Document a bounded per-authenticated-user upload rate and window in `ProfileImageRules`
   (e.g. 10 uploads per hour per user) and note multi-instance behavior limitations
2. Register a rate limiter in `Profile.Api/Program.cs` using ASP.NET Core's built-in
   `RateLimiterMiddleware` with a fixed/sliding window policy keyed on the user's `sub` claim
3. Return `429 Too Many Requests` with a `Retry-After` header when the limit is exceeded
4. Rejected attempts must leave the current profile picture unchanged
5. Other users retain independent allowances; anonymous/cross-owner requests still get the
   normal auth denial
6. Add deterministic HTTP tests: allowed upload, rejection (429), unchanged state, window
   recovery — no `Thread.Sleep` in tests
7. Update threat model T14 and verification evidence
8. Close issue #98 in the PR description

**Acceptance criteria:**
- Documented rate/window in `ProfileImageRules`
- 429 + Retry-After returned when limit exceeded
- Rejected upload leaves profile unchanged
- Tests cover all required scenarios without sleeping

---

## Suggested order of work

```
M5-02 (Contracts)   ──┐
                       ├──► M5-03 (AppHost)  ──► M5-04 (Azure deploy)
M5-01 (ServiceDefs) ──┘
                                                    │
M5-05 (Config/Secrets) ─────────────────────────── ┘ (needed before deploy)
M5-06 (README/Diagram) — can run in parallel, finish before PR

M5-07 (Dimension limit)  ─┐  can be worked in parallel with
M5-08 (Rate limit)        ─┘  Aspire work; must be merged before final PR
```

M5-01 and M5-02 can be worked in parallel since they don't touch the same files.
M5-03 depends on both being merged first so the AppHost can reference ServiceDefaults and Contracts.
M5-04 cannot start until M5-03 is running locally and M5-05 config is in place.

---

## PR review rule

A different team member must review each implementation PR before merge (same rule as M4).
Link each PR to its work item number (M5-01 through M5-06) in the PR description.

---

## Deliverables checklist

- [ ] `src/ServiceDefaults/` project — wired into all 7 services
- [ ] `src/Contracts/` project — shared DTOs
- [ ] `src/AppHost/` project — composes all services, databases, and frontend
- [ ] `aspire run` starts everything healthy (dashboard screenshot in `docs/evidence/`)
- [ ] Azure Container Apps deployment with public HTTPS URLs
- [ ] Evidence in `docs/evidence/`: deployment output, Azure screenshot, container registry, URLs
- [ ] No secrets in source control
- [ ] `docs/configuration.md` — required secrets documented
- [ ] Updated `README.md` with Aspire-first run instructions
- [ ] Updated architecture diagram
- [ ] Profile picture dimension limit implemented and tested (issue #97)
- [ ] Profile picture upload rate limit implemented and tested (issue #98)
- [ ] GitHub PR: `feature/milestone-5-aspire-azure` → integration branch
- [ ] Presentation deck — `.pptx` submitted on Lea (covered separately)
