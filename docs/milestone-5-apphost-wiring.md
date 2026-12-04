# Milestone 5 AppHost wiring plan

Work item [M5-03 (#105)](https://github.com/Web-III-Team/Web_III_FinalProject/issues/105).
ServiceDefaults is on the milestone branch through [PR #110](https://github.com/Web-III-Team/Web_III_FinalProject/pull/110).
Start implementation after [Contracts (#104)](https://github.com/Web-III-Team/Web_III_FinalProject/issues/104)
is reviewed and merged. The resource names and frontend port below are proposed
for team review. The APIs' current configuration keys and dependencies come
from the code on the milestone branch.

## API and PostgreSQL resources

Create a .NET 10 C# AppHost under `src/AppHost` with the Aspire 17 project
templates and add it to `ClubEvents.slnx`. Register the seven API projects by
path with `AddDotnetProject` from `Aspire.Hosting.Dotnet`.

| API resource | Project | PostgreSQL server / database resource | Connection name the API reads |
|---|---|---|---|
| `clubs` | `src/Clubs.Api/Clubs.Api.csproj` | `clubs-pg` / `clubs-db` | `ClubsDb` |
| `events` | `src/Events.Api/Events.Api.csproj` | `events-pg` / `events-db` | `EventsDb` |
| `registration` | `src/Registration.Api/Registration.Api.csproj` | `registration-pg` / `registration-db` | `Registration` |
| `attendance` | `src/Attendance.Api/Attendance.Api.csproj` | `attendance-pg` / `attendance-db` | `Attendance` |
| `venues` | `src/Venues.Api/Venues.Api.csproj` | `venues-pg` / `venues-db` | `VenuesDb` |
| `feedback` | `src/Feedback.Api/Feedback.Api.csproj` | `feedback-pg` / `feedback-db` | `FeedbackDb` |
| `profile` | `src/Profile.Api/Profile.Api.csproj` | `profile-pg` / `profile-db` | `ProfileDb` |

Give each local PostgreSQL server a data volume with `WithDataVolume()`. Use
`WithReference(database, connectionName)` on each API and wait for its own
database to become healthy. The explicit name lets the existing API code keep
reading its current `ConnectionStrings__<name>` setting for both Aspire and
standalone runs. Use distinct names for the API, database, and server
resources. [Aspire PostgreSQL hosting](https://aspire.dev/integrations/databases/postgres/postgres-host/) ·
[Named connection references](https://aspire.dev/app-host/migrate-from-docker-compose/)

In the AppHost run, set `<Service>__UseInMemory=false` for Registration,
Attendance, Venues, Feedback, and Profile. Keep the standalone development
defaults. Keep Feedback's attendance verification enabled.

Bootstrap each fresh local database with its service's schema. The Clubs,
Events, Registration, and Attendance Data projects already contain EF Core
migrations. Venues and Feedback have SQL schemas under `database/venues` and
`database/feedback`, but those scripts also create policies for Supabase's
`service_role`; their unguarded `CREATE POLICY` statements are not repeat-safe.
Profile's `database/profile/schema.sql` additionally references hosted roles
and `storage.buckets`. Do not run any of these three hosted setup scripts
unchanged against a fresh stock PostgreSQL container. Provide a reviewed,
idempotent local bootstrap for each service's owned tables and intended local
role/permissions; keep hosted auth/storage provisioning separate. Do not remove
or weaken production policy setup to make local startup pass. A fresh-volume
run must create the tables, and a repeat run must preserve records and complete
without duplicate-policy errors. The Registration and Attendance
`auth-hook.sql` is for hosted auth, separate from their business migrations.

## Service-to-service HTTP

Give each caller a resource reference to the API it calls. Inject the logical
address through the existing configuration key during an AppHost run.

| Caller | Target | Existing key | Local Aspire value |
|---|---|---|---|
| Events | Clubs | `Services__Clubs__BaseUrl` | `https+http://clubs` |
| Registration | Events | `EventPlanning__BaseUrl` | `https+http://events` |
| Attendance | Events | `EventPlanning__BaseUrl` | `https+http://events` |
| Attendance | Registration | `Registration__BaseUrl` | `https+http://registration` |
| Feedback | Attendance | `Services__Attendance__BaseUrl` | `https+http://attendance` |

ServiceDefaults already enables discovery for the HTTP clients. All five
call sites currently check the scheme before sending a request, so update
those checks to recognize the expected logical target in local composition.
Preserve validation of direct HTTPS endpoints, the existing standalone URL
rules, bearer-token forwarding, and the failure responses when a dependency
is unavailable. For deployment, confirm HTTPS endpoint resolution with Dylan
before using a logical address for a call that carries a user token.
[Aspire service discovery](https://aspire.dev/fundamentals/service-discovery/)

## React frontend and configuration

Register `src/ClubEvents.Client` as `client` with the Aspire JavaScript
integration's `AddViteApp`. That integration provides an HTTP endpoint and a
`PORT` value for the Vite listener. Update the fixed port in the current
`dev` script and Vite configuration so the listener can use the
AppHost-assigned port, with 5175 as the standalone default. Set the existing
Aspire endpoint's browser-facing port to 5175 for local runs. Verify that the
URL users open remains `http://localhost:5175`, the origin already allowed
by the APIs and used for `/oauth/callback`. [Aspire Vite integration](https://aspire.dev/integrations/frameworks/javascript/)

| Browser variable | AppHost source |
|---|---|
| `VITE_REGISTRATION_API_URL` | Browser-reachable Registration endpoint |
| `VITE_ATTENDANCE_API_URL` | Browser-reachable Attendance endpoint |
| `VITE_PROFILE_API_URL` | Browser-reachable Profile endpoint |

The selected frontend calls these three APIs. Events and Clubs participate
through server-side discovery. Confirm with Dylan which additional frontends,
if any, the Azure demo needs before adding public ingress.

Use the same identity provider for the browser and APIs. Coordinate
`Auth__Authority`, `Auth__Audience`, and the frontend's
`VITE_SUPABASE_URL`, `VITE_SUPABASE_PUBLISHABLE_KEY`, and
`VITE_OAUTH_CLIENT_ID` with [M5-05 (#107)](https://github.com/Web-III-Team/Web_III_FinalProject/issues/107).
For durable Profile uploads, the Profile API alone needs
`Supabase__Url`, `Supabase__ServiceRoleKey`, and the private bucket configured
by `Supabase__BucketName`. Keep privileged keys and connection strings
server-side. For Azure, coordinate the exact CORS origins and OAuth callback,
how the built React files are served, and how their public API URLs are
supplied to the build or loaded at runtime. [Supabase API keys](https://supabase.com/docs/guides/getting-started/api-keys)

## Checks before handing off to Azure

1. Build and test `ClubEvents.slnx` and run the frontend's tests and build.
2. Start a fresh AppHost run. Check the frontend, seven API resources, and
   seven databases. Use the existing `/health` routes and verify database
   readiness separately with a real business read or write.
3. Sign in to the frontend as an organizer or staff member. Use a published
   test event to configure registration from the UI and then open an
   attendance session. Confirm both APIs resolved Events and returned the
   expected responses. Check the remaining dependency links with targeted
   requests.
4. Restart the AppHost and read the same registration or session record to
   verify persistence. Capture the healthy dashboard at
   `docs/evidence/m5-aspire-dashboard.png`.
5. Stop Aspire and start Clubs on its own with
   `dotnet run --project src/Clubs.Api --launch-profile http`. Check
   `http://localhost:5101/health` and record it as a standalone host check.
