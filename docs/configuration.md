# Configuration and secrets

Work item **M5-05** ([#107](https://github.com/Web-III-Team/Web_III_FinalProject/issues/107)). Owner: Jaden. Reviewer: Felipe.

This is the single list of every setting the seven APIs and the browser clients read, which ones are secret, and
where each value comes from in every environment. Resource and connection names match
[`docs/milestone-5-apphost-wiring.md`](milestone-5-apphost-wiring.md).

`tests/Configuration.Tests` enforces the rules below on every build: secret-named settings must be empty in committed
files, no value may look like a credential, `Auth:Authority` must be HTTPS, base `appsettings.json` must not enable
in-memory or unverified modes, `.env.example` files may only hold browser-safe names, every API has a
`UserSecretsId`, and every secret setting is documented here.

---

## 1. Rules

- **Nothing secret in the repository or the images.** Committed `appsettings*.json` keep secret settings as `""`.
  Container images are built from the repository, so they carry no secrets either.
- **Secrets reach a process only at run time**: user-secrets for a standalone local run, the AppHost's parameters for
  an Aspire run, and Container App secrets in Azure.
- **Only public values reach the browser**: the Supabase project URL, the publishable/anon key, the public OAuth
  client ID, and API URLs. Never the service-role key, a database password, or a client secret.
- **`appsettings.Development.json`** may hold non-sensitive local defaults (in-memory mode, the Supabase project's
  public auth URL, localhost origins). It is never used for production values.
- **Environment variables** use `__` for nesting: `ConnectionStrings:ProfileDb` becomes
  `ConnectionStrings__ProfileDb`.

| Environment | Where values come from |
|---|---|
| Unit and integration tests | Test doubles and in-memory settings only; no real secrets, no network |
| Local, one service (`dotnet run`) | `appsettings.Development.json` defaults + `dotnet user-secrets` for that project |
| Local, whole system (`aspire run`) | AppHost: resource references (databases, service URLs) + AppHost parameters stored in the AppHost's user-secrets |
| Azure Container Apps (`aspire deploy`) | AppHost parameters supplied at deploy time; secret parameters become Container App secrets |
| Source control | Empty placeholders and public, non-sensitive defaults only |

---

## 2. Server settings by service

"Secret" settings must never be committed. The AppHost column is the value or parameter the AppHost supplies during
`aspire run` and in Azure.

### Shared by all seven APIs

| Setting | Secret? | Standalone local | AppHost / Azure |
|---|---|---|---|
| `Auth:Authority` | No | `appsettings.Development.json` (Supabase project URL + `/auth/v1`) or user-secrets | Parameter `auth-authority` → `Auth__Authority` |
| `Auth:Audience` | No | `authenticated` | Parameter `auth-audience` (value `authenticated`) → `Auth__Audience` |
| `OTEL_EXPORTER_OTLP_ENDPOINT` | No | Unset (telemetry export off) | Set automatically by Aspire (ServiceDefaults) |
| `APPLICATIONINSIGHTS_CONNECTION_STRING` | **Yes** | Unset | Only if the team adds Application Insights; supplied by Azure, never committed |

### Per service

| Service | Setting | Secret? | Standalone local | AppHost / Azure |
|---|---|---|---|---|
| Clubs | `ConnectionStrings:ClubsDb` | **Yes** | user-secrets | Reference to database `clubs-db` (connection name `ClubsDb`) |
| Clubs | `Cors:AllowedOrigins:0..n` | No | Empty (the Clubs & Events client uses its Vite proxy locally) | Azure: parameter `clubs-client-origin`; allows GET, POST, PATCH |
| Events | `ConnectionStrings:EventsDb` | **Yes** | user-secrets | Reference to `events-db` (`EventsDb`) |
| Events | `Services:Clubs:BaseUrl` | No | `http://localhost:5101` | `https+http://clubs` (service discovery) |
| Events | `Cors:AllowedOrigins:0..n` | No | Empty (the Clubs & Events client uses its Vite proxy locally) | Azure: parameter `clubs-client-origin`; allows GET, POST, PUT |
| Registration | `ConnectionStrings:Registration` | **Yes** | user-secrets, or `Registration:UseInMemory=true` | Reference to `registration-db` (`Registration`) |
| Registration | `EventPlanning:BaseUrl` | No | `http://localhost:5102` | `https+http://events` |
| Registration | `Client:AllowedOrigins:0..n` | No | `http://localhost:5175` | The deployed client's HTTPS origin |
| Registration | `Registration:UseInMemory` | No | `true` (Development only) | `false` |
| Attendance | `ConnectionStrings:Attendance` | **Yes** | user-secrets, or `Attendance:UseInMemory=true` | Reference to `attendance-db` (`Attendance`) |
| Attendance | `EventPlanning:BaseUrl` | No | `http://localhost:5102` | `https+http://events` |
| Attendance | `Registration:BaseUrl` | No | `http://localhost:5104` | `https+http://registration` |
| Attendance | `Client:AllowedOrigins:0..n` | No | `http://localhost:5175` | The deployed client's HTTPS origin |
| Attendance | `Attendance:UseInMemory` | No | `true` (Development only) | `false` |
| Venues | `ConnectionStrings:VenuesDb` | **Yes** | user-secrets, or `Venues:UseInMemory=true` | Reference to `venues-db` (`VenuesDb`) |
| Venues | `Cors:AllowedOrigins:0..n` | No | `http://localhost:5173` | `aspire run` adds `http://localhost:5176`; Azure: parameter `venues-client-origin` |
| Venues | `Venues:UseInMemory` | No | `true` (Development only) | `false` |
| Feedback | `ConnectionStrings:FeedbackDb` | **Yes** | user-secrets, or `Feedback:UseInMemory=true` | Reference to `feedback-db` (`FeedbackDb`) |
| Feedback | `Services:Attendance:BaseUrl` | No | `http://localhost:5105` | `https+http://attendance` |
| Feedback | `Feedback:AllowUnverifiedAttendance` | No | `false` (Development-only opt-in; ignored elsewhere) | `false`, never set |
| Feedback | `Cors:AllowedOrigins:0..n` | No | `http://localhost:5174` | `aspire run` adds `http://localhost:5178`; Azure: parameter `feedback-client-origin` |
| Feedback | `Feedback:UseInMemory` | No | `true` (Development only) | `false` |
| Profile | `ConnectionStrings:ProfileDb` | **Yes** | user-secrets, or `Profile:UseInMemory=true` | Reference to `profile-db` (`ProfileDb`) |
| Profile | `Supabase:Url` | No | user-secrets | Parameter `supabase-url` → `Supabase__Url` |
| Profile | `Supabase:ServiceRoleKey` | **Yes — highest impact** | user-secrets | Secret parameter `supabase-service-role-key` → `Supabase__ServiceRoleKey` |
| Profile | `Supabase:BucketName` | No | `profile-pictures` | `profile-pictures` (committed default) |
| Profile | `Cors:AllowedOrigins:0..n` | No | `http://localhost:5175`, `http://localhost:5177` | The deployed client's HTTPS origin |
| Profile | `Profile:UseInMemory` | No | `true` (Development only) | `false` |

Notes:

- The key is **`Supabase:ServiceRoleKey`**. Don't introduce a second name such as `Supabase:ServiceKey`.
- The service-role key bypasses row-level security for the whole Supabase project. Only Profile receives it, it is
  never logged, and it never reaches a browser or another service.
- PostgreSQL passwords for the AppHost's database containers are generated by Aspire as secret parameters
  (`<server>-password`, e.g. `clubs-pg-password`) and kept in the AppHost's user-secrets locally and as Container App
  secrets in Azure. They are never written into a settings file.
- Service-to-service calls forward the caller's bearer token, so no service-to-service secret exists.

---

## 3. Browser settings

Vite embeds `VITE_*` values into the built JavaScript, so **every one of these is public**. Real values go in each
client's git-ignored `.env.local` (or are supplied by the AppHost); `.env.example` holds names only.

| Client | Variable | Value |
|---|---|---|
| `ClubEvents.Client` (Registration, Attendance, Profile) | `VITE_SUPABASE_URL` | `https://<ref>.supabase.co` |
| | `VITE_SUPABASE_PUBLISHABLE_KEY` | Supabase publishable (anon) key |
| | `VITE_OAUTH_CLIENT_ID` | Public OAuth client ID (never a client secret) |
| | `VITE_REGISTRATION_API_URL`, `VITE_ATTENDANCE_API_URL`, `VITE_PROFILE_API_URL` | Browser-reachable API endpoints (AppHost supplies them) |
| `ClubsEvents.Client` (Clubs, Events) | `VITE_SUPABASE_URL`, `VITE_SUPABASE_ANON_KEY` | Same project and public key |
| | `VITE_CLUBS_API_URL`, `VITE_EVENTS_API_URL` | Production: absolute HTTPS URLs. Development: optional; defaults to the Vite proxy paths `/api/clubs`, `/api/events` |
| | `CLUBS_API_TARGET`, `EVENTS_API_TARGET` | Dev-proxy targets only; not embedded in the bundle (`aspire run` points them at the AppHost endpoints) |
| `Venues.Client` | `VITE_SUPABASE_URL`, `VITE_SUPABASE_ANON_KEY`, `VITE_VENUES_API_URL` | Same project and public key; Venues API URL |
| `Feedback.Client` | `VITE_SUPABASE_URL`, `VITE_SUPABASE_ANON_KEY`, `VITE_FEEDBACK_API_URL` | Same project and public key; Feedback API URL |

The two key names (`VITE_SUPABASE_PUBLISHABLE_KEY` and `VITE_SUPABASE_ANON_KEY`) hold the same public key: the
AppHost passes its `supabase-publishable-key` parameter under whichever name each client reads.

**Production runtime config.** All four clients are served in Azure by a small Node server (`server.mjs`, copied
to `dist/server.mjs` by `npm run build`) that answers `/runtime-config.js` with only that client's keys above.
Each client's `src/config.ts` `setting()` helper reads that file first and never falls back to Vite's build-time
values in production. Every server refuses to start unless each `*_URL` is an HTTPS origin and the browser key
starts with `sb_publishable_`, so a misconfigured service-role key can't reach a browser.

---

## 4. AppHost parameters

For Felipe's AppHost (M5-03) and Dylan's deployment (M5-04). Names are lowercase-kebab like the other resources.

| Parameter | Secret | Goes to | Value |
|---|---|---|---|
| `auth-authority` | No | All seven APIs: `Auth__Authority` | `https://<ref>.supabase.co/auth/v1` |
| `auth-audience` | No | All seven APIs: `Auth__Audience` | `authenticated` |
| `supabase-url` | No | Profile: `Supabase__Url`; all four clients: `VITE_SUPABASE_URL` | `https://<ref>.supabase.co` |
| `supabase-publishable-key` | No (public) | `client`: `VITE_SUPABASE_PUBLISHABLE_KEY`; `venues-client`, `feedback-client`, `clubs-client`: `VITE_SUPABASE_ANON_KEY` | Supabase publishable key (`sb_publishable_…`) |
| `oauth-client-id` | No (public) | `client`: `VITE_OAUTH_CLIENT_ID` | Supabase OAuth Server client ID |
| `supabase-service-role-key` | **Yes** | Profile only: `Supabase__ServiceRoleKey` | Supabase service-role key |
| `client-origin` | No (Azure only) | Registration, Attendance: `Client__AllowedOrigins__0`; Profile: `Cors__AllowedOrigins__0` | The `client` app's HTTPS origin |
| `venues-client-origin` | No (Azure only) | Venues: `Cors__AllowedOrigins__0` | The `venues-client` app's HTTPS origin |
| `feedback-client-origin` | No (Azure only) | Feedback: `Cors__AllowedOrigins__0` | The `feedback-client` app's HTTPS origin |
| `clubs-client-origin` | No (Azure only) | Clubs and Events: `Cors__AllowedOrigins__0` | The `clubs-client` app's HTTPS origin |

The four origin parameters exist only in publish mode. Each is a bare origin such as
`https://venues-client.<environment-domain>`, with no path or trailing slash.

```csharp
var authority       = builder.AddParameter("auth-authority");
var audience        = builder.AddParameter("auth-audience");
var supabaseUrl     = builder.AddParameter("supabase-url");
var serviceRoleKey  = builder.AddParameter("supabase-service-role-key", secret: true);

profile.WithEnvironment("Auth__Authority", authority)
       .WithEnvironment("Auth__Audience", audience)
       .WithEnvironment("Supabase__Url", supabaseUrl)
       .WithEnvironment("Supabase__ServiceRoleKey", serviceRoleKey);
// Auth__Authority and Auth__Audience go to every API the same way.
```

The AppHost must not contain a real value for any of these. Values come from the places in §5.

---

## 5. Setting values

### Standalone service (one project)

Every API has a `UserSecretsId`. Run from the repository root:

```bash
dotnet user-secrets set "Supabase:ServiceRoleKey" "<service-role key>" --project src/Profile.Api
```

```bash
dotnet user-secrets set "ConnectionStrings:ProfileDb" "Host=<host>;Port=5432;Database=postgres;Username=<user>;Password=<password>;SSL Mode=VerifyFull" --project src/Profile.Api
```

The same pattern works for any setting in §2 and any API project. List or clear them with
`dotnet user-secrets list --project <api>` and `dotnet user-secrets clear --project <api>`. User-secrets are stored
in your user profile, outside the repository.

### Whole system (`aspire run`)

Give the AppHost its parameters once (they're stored in the AppHost's user-secrets):

```bash
dotnet user-secrets set "Parameters:supabase-service-role-key" "<service-role key>" --project src/AppHost
```

```bash
dotnet user-secrets set "Parameters:auth-authority" "https://<ref>.supabase.co/auth/v1" --project src/AppHost
```

Repeat for `auth-audience`, `supabase-url`, `supabase-publishable-key` and `oauth-client-id`.
Local composition can start without these parameters. Set them before verifying sign-in or private picture uploads.
Keep the local OAuth redirect registered as `http://localhost:5175/oauth/callback`.

Local browser addresses under `aspire run`: `client` http://localhost:5175, `venues-client` http://localhost:5176,
`feedback-client` http://localhost:5178, `clubs-client` http://localhost:5179.

### Azure (`aspire deploy`)

See [the Azure deployment checkpoint runbook](milestone-5-azure-deploy.md) for the actual public/internal topology, `*-connection` AppHost secret names, secure setup helper and remaining live checks. The `client-origin`, `venues-client-origin`, `feedback-client-origin` and `clubs-client-origin` parameters supply each API's exact production CORS origin. The frontend reads a strict public runtime configuration; Vite build-time variables alone cannot configure its deployed API addresses.

`aspire deploy` asks for every parameter that has no value and passes secret parameters to Azure as Container App
secrets, so they never appear in the image or the repository. In a pipeline, supply them as protected pipeline
variables named `Parameters__<name>` (for example `Parameters__supabase-service-role-key`). Never print them in
command output kept as evidence.

### Rotation

- **Service-role key**: rotate in Supabase (Settings → API), update the AppHost parameter / Container App secret and
  each developer's user-secrets, then restart Profile.
- **Database passwords**: rotate the source (Supabase or the Aspire-generated parameter), then update every
  connection string that uses it.
- **JWT signing keys**: Supabase rotates its asymmetric keys through JWKS; the APIs pick up new keys automatically.

---

## 6. Audit record

Done 2026-12-04 on `feature/milestone-5-aspire-azure` (`e06b6b1`).

| Check | Command | Result |
|---|---|---|
| Committed settings files | Every `src/**/appsettings*.json`, each leaf listed | Clean. Secret settings are all `""`; only the public auth URL and localhost values are set |
| History: Supabase keys in JSON (plan's check) | `git log --all -S supabase -- '*.json'` | Two commits, both adding the public `Auth:Authority` URL only. No keys |
| History: credential patterns, all branches | `git log --all -G '<pattern>'` for JWTs, `sb_secret_`, `sb_publishable_`, `Password=…`, `AccountKey=`, `ServiceRoleKey` values, private-key headers | No JWTs, Supabase keys, storage keys or private keys. Two `Password=` matches: the literal placeholder `YOUR_DB_PASSWORD` in `database/venues/README.md`, and a fake value for a made-up host (`db.internal`) inside a peer-review test result file. Neither is a real credential |
| History: committed `.env` files | `git log --all --diff-filter=A --name-only` | None except `.env.example` files |
| Missing `UserSecretsId` | Inspected every `*.Api.csproj` | Clubs and Events were missing one; added (`club-events-clubs-api`, `club-events-events-api`) |
| `.gitignore` | Inspected | Added `**/appsettings.*.Local.json` next to the existing `.env`, `.env.*` and `**/appsettings.Local.json` rules |

Re-run the automated part any time with `dotnet test tests/Configuration.Tests`. The history search is manual: repeat
the `git log --all -G` commands above before the final milestone PR.
