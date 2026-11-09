# Club Registry and Event Planning: backend foundation

Owner: Felipe. Work item: [#23](https://github.com/Web-III-Team/Web_III_FinalProject/issues/23).

The foundation provides independent .NET 10 hosts and separate Domain/Data/Api projects. The [security checkpoint](clubs-events-security.md) adds bearer validation and protected `/access` policy checks alongside anonymous `GET /health`. Club Registry has [create/retrieve](clubs-create-read.md) and [management operations](clubs-organizers-status.md). Event Planning has [draft operations](events-drafts.md); the services are not feature-complete.

## Build and run

Use the SDK selected by `global.json` (.NET 10.0.400 or a compatible later patch).

```powershell
dotnet restore ClubEvents.slnx
dotnet build ClubEvents.slnx --no-restore
dotnet test ClubEvents.slnx --no-build --no-restore
```

Start either API in its own terminal; no database, OAuth provider, Feedback API, or teammate service is needed for liveness:

```powershell
dotnet run --project src/Clubs.Api --no-build --no-restore --launch-profile http
dotnet run --project src/Events.Api --no-build --no-restore --launch-profile http
```

| Service | Health | Development Swagger |
|---|---|---|
| Club Registry | http://localhost:5101/health | http://localhost:5101/swagger/index.html |
| Event Planning | http://localhost:5102/health | http://localhost:5102/swagger/index.html |

The response identifies the service and returns status `ok`. This is host liveness only: it does not assert that the database, OAuth, or dependency APIs are ready. Unknown routes return 404; unsupported methods on known paths return 405 (for example GET /clubs, since listing is not implemented). Swagger is available only in Development.

Optional HTTPS requires a trusted development certificate (`dotnet dev-certs https --trust`); run with `--launch-profile https`. Clubs uses HTTPS 7101 and Events HTTPS 7102. Do not bypass certificate validation. HTTP profiles are for local development verification; deployment TLS must be configured separately.

## Layer and data boundaries

```text
Clubs.Api  -> Clubs.Data  -> Clubs.Domain
Events.Api -> Events.Data -> Events.Domain
```

Each API also references its own Domain directly. Domain projects have no package dependencies. Clubs.Domain owns club/assignment entities; Events.Domain owns the planned event. Data projects contain EF Core contexts; they have no web-host or cross-service references. The contexts reserve `clubs` and `events` schemas and place their migration history in the same owned schema.

Configure `ConnectionStrings__ClubsDb` and `ConnectionStrings__EventsDb` through local environment variables or another secret provider before database-backed operations are introduced. No connection values are committed. Missing/blank configuration fails clearly when the corresponding context is resolved, while `/health` remains available. There is no database fallback, startup schema creation, migration execution, or automatic seed.

Both services have generated migrations for their owned entities. Do not interpret a successful model/configuration test as proof of PostgreSQL connectivity, persistence, permissions, or TLS. Review/apply migrations explicitly and verify them against isolated PostgreSQL. Production/Supabase connections must validate database TLS certificates.

## Verification scope

The foundation integration suites cover anonymous liveness, route/verb isolation, context configuration and owned schemas without opening a database connection. Existing Feedback tests remain separate. Clubs.UnitTests and Events.UnitTests cover their domain rules; opt-in PostgreSQL tests are reported separately.

Local authentication and operation-specific authorization are documented in the security checkpoint. Before business routes are exposed, the team must still agree organizer identity/ownership, service-to-service credentials, and the published-event contract used by Registration. Shared React/login integration must coordinate with Dylan's existing work.

Checkpoint verification on November 5, 2026: solution build passed with zero warnings/errors; 52 tests passed (16 new foundation cases and 36 existing Feedback cases), with four existing Feedback PostgreSQL tests skipped for missing isolated connections. Both APIs were started separately on their HTTP profiles: health returned the expected JSON, OpenAPI included `/health`, and Swagger returned HTTP 200. Temporary hosts were stopped afterward. HTTPS and live PostgreSQL were not verified.

The sandboxed baseline test host could not connect and the sandboxed build failed without compiler diagnostics. Restore/build/tests succeeded outside that sandbox with permission; no assertions were weakened. A separate read-only Codex review following the repository review-agent instructions found no blocking foundation defects. Human local verification and teammate PR approval remain outstanding.
