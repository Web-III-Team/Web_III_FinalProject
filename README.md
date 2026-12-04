# John Abbott Club Events — Web III Final Project

Seven services for managing club events at John Abbott College.

## Milestone 5 Quick Start

The planned local entry point is `aspire run`. This draft covers the startup
flow to verify once the [AppHost](https://github.com/Web-III-Team/Web_III_FinalProject/issues/105)
lands. Use the standalone example or the Milestone 3 instructions below to run
services in the meantime.

### Run the full application with Aspire

Use the .NET 10 SDK, the Aspire CLI, Node.js with npm, and a running
container runtime for the local PostgreSQL resources. The final instructions
will include the environment configuration from
[M5-05](https://github.com/Web-III-Team/Web_III_FinalProject/issues/107).

On `feature/milestone-5-aspire-azure`, open a terminal at the repository root
and start Aspire from the AppHost directory.

```sh
cd src/AppHost
aspire run
```

Open the dashboard URL printed in the terminal. The expected result is a
healthy React frontend, seven APIs, and seven PostgreSQL databases. Open the
frontend from the dashboard to check a workflow that calls more than one API.

### Run a standalone API

From the repository root, start the Clubs API with its local HTTP profile.

```sh
dotnet run --project src/Clubs.Api --launch-profile http
```

Open [the Clubs health endpoint](http://localhost:5101/health) to check that
the API is running. Database-backed operations require additional
configuration. See [the Clubs and Events setup guide](docs/clubs-events-setup.md).

### Azure deployment

The target is Azure Container Apps with images published to Azure Container
Registry. The [Milestone 5 architecture](docs/architecture.md) shows the
planned deployment and database ownership.

[M5-04](https://github.com/Web-III-Team/Web_III_FinalProject/issues/106)
tracks the deployment. After a successful deployment, look for the verified
HTTPS endpoints in `docs/evidence/public-urls.md`. The deployment command
output, resource inventory, and registry evidence will also go under
`docs/evidence/`.

After the demo and grading, use `aspire destroy` from the AppHost directory
or delete the dedicated Azure resource group, subject to the instructor's
retention requirements.

Milestone 3 branch integration and validation are recorded in
[the integration report](docs/milestone-3-integration.md). The original issue #1
sample-only Feedback demo is preserved separately in
[`src/Feedback.Demo`](src/Feedback.Demo/README.md); it is not the active Milestone 3 API.

## Milestone 3 Services

### Jaden Mayoff

| Service | Port | Branch | PR |
|---|---|---|---|
| **Venue Booking** | 5103 (HTTPS) | `jaden/venue-booking` | [#5](https://github.com/Web-III-Team/Web_III_FinalProject/pull/5) |
| **Event Feedback** | 5106 (HTTPS) | `jaden/event-feedback` | [#6](https://github.com/Web-III-Team/Web_III_FinalProject/pull/6) |

### Dylan

Dylan's Registration and Attendance work uses separate Domain, Data, and API projects with a React/TypeScript client in `src/ClubEvents.Client`. Registration supports event settings, sign-up, and cancellation. Attendance business operations are included in Milestone3. Authentication uses validated bearer tokens and named role policies. See [the sprint record](docs/sprints/milestone-3-dylan/README.md) for agents, skills, stories, validation, and remaining integration gates.

### Felipe

Felipe's [Club Registry and Event Planning foundation](docs/clubs-events-setup.md) adds separate Domain/Data/Api projects and independently runnable health endpoints for Clubs (5101) and Events (5102). Club Registry includes create/retrieve operations and a generated EF migration, plus [management contracts](docs/clubs-organizers-status.md) for organizer assignments, active/inactive status, and eligibility lookup for Event Planning. Event Planning adds [create/read/edit draft contracts](docs/events-drafts.md) with ownership checks, Club Registry HTTP eligibility and versioned edits, plus [publication and cancellation operations](docs/events-lifecycle.md). Felipe's [React workspace](docs/clubs-events-client.md) provides club/event forms and Google/Microsoft PKCE sign-in wiring.

---

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) (10.0.x)
- [Node.js 20+](https://nodejs.org/) and npm (for React clients)
- A [Supabase](https://supabase.com/) project (for auth + database in production)

---

## Milestone 3 Quick Start — Standalone Development

Both of Jaden's services ship with an in-memory repository mode that requires no database connection.

### 1. Clone and restore

```sh
git clone https://github.com/Web-III-Team/Web_III_FinalProject.git
cd Web_III_FinalProject
git checkout Milestone3
dotnet restore ClubEvents.slnx
```

### 2. Run Venue Booking API

```sh
dotnet run --project src/Venues.Api --launch-profile https
```

The API listens on `https://localhost:5103`.  
Swagger UI: <https://localhost:5103/swagger/index.html>

In-memory mode is on by default (`Venues:UseInMemory: true` in `appsettings.Development.json`).  
Three rooms are pre-seeded: **Herzberg 101**, **Herzberg 202**, and **Stewart Auditorium**.

### 3. Run Event Feedback API

```sh
dotnet run --project src/Feedback.Api --launch-profile https
```

The API listens on `https://localhost:5106`.  
Swagger UI: <https://localhost:5106/swagger/index.html>

In-memory mode is on by default (`Feedback:UseInMemory: true` in `appsettings.Development.json`).

### 4. Run the React Clients

```sh
# Venue Booking client
cd src/Venues.Client
cp .env.local.example .env.local   # fill in VITE_SUPABASE_URL, VITE_SUPABASE_ANON_KEY, VITE_API_URL
npm install
npm run dev
# → http://localhost:5173

# Event Feedback client
cd src/Feedback.Client
cp .env.local.example .env.local
npm install
npm run dev
# → http://localhost:5174
```

---

## Endpoints

### Venue Booking API (`https://localhost:5103`)

| Method | Path | Auth | Description |
|---|---|---|---|
| `GET` | `/rooms` | `AuthenticatedRead` | List all rooms |
| `POST` | `/venue-bookings` | `OrganizerWrite` | Create a booking |
| `GET` | `/venue-bookings/{id}` | `AuthenticatedRead` | Get booking detail |
| `POST` | `/venue-bookings/{id}/cancel` | `OrganizerWrite` | Cancel a booking |

**`OrganizerWrite`** — requires `user_role` claim of `organizer` or `staff`.  
**`AuthenticatedRead`** — requires any valid JWT.

### Event Feedback API (`https://localhost:5106`)

| Method | Path | Auth | Description |
|---|---|---|---|
| `POST` | `/feedback` | `StudentSubmit` | Submit feedback for an event |
| `GET` | `/feedback/{id}` | `AuthenticatedRead` | Get a specific submission |
| `GET` | `/events/{eventId}/feedback-summary` | **Public** | Aggregate summary (no token needed) |

**`StudentSubmit`** — requires `user_role` claim of `student`, `organizer`, or `staff`.

---

## Running Tests

```sh
dotnet test ClubEvents.slnx
```

Unit tests use in-memory repositories and a `WebApplicationFactory` — no database or Supabase connection required.

---

## Production Setup (Supabase)

### Database schemas

Run the SQL files in the Supabase SQL Editor (in this order):

1. `database/venues/schema.sql`
2. `database/feedback/schema.sql`

### Configure user secrets (local development against real DB)

```sh
# Venue Booking
dotnet user-secrets set "ConnectionStrings:Venues" "Host=...;Database=postgres;Username=postgres;Password=..." \
  --project src/Venues.Api
dotnet user-secrets set "Venues:UseInMemory" "false" --project src/Venues.Api
dotnet user-secrets set "Auth:Authority" "https://<project>.supabase.co/auth/v1" --project src/Venues.Api
dotnet user-secrets set "Auth:Audience" "authenticated" --project src/Venues.Api

# Event Feedback
dotnet user-secrets set "ConnectionStrings:Feedback" "Host=...;Database=postgres;Username=postgres;Password=..." \
  --project src/Feedback.Api
dotnet user-secrets set "Feedback:UseInMemory" "false" --project src/Feedback.Api
dotnet user-secrets set "Auth:Authority" "https://<project>.supabase.co/auth/v1" --project src/Feedback.Api
dotnet user-secrets set "Auth:Audience" "authenticated" --project src/Feedback.Api
```

See `database/venues/README.md` and `database/feedback/README.md` for full setup guides including EF Core migrations.

---

## Architecture

See [the Milestone 5 architecture draft](docs/architecture.md) for service and
database ownership, Aspire composition, and the planned Azure deployment.

See [`docs/architecture-reflection.md`](docs/architecture-reflection.md) for a detailed write-up covering:

- Layered architecture decisions (Domain → Data → Api → Client)
- Work division across team members
- AI agent acceleration and manual corrections
- Human validation gate effectiveness

---

## Solution Structure

The Milestone 5 plan adds three projects under `src/`:

| Project | Purpose |
|---|---|
| `AppHost/` | Composes the APIs, PostgreSQL resources, and frontend for local development and Azure deployment. |
| `ServiceDefaults/` | Shares health endpoints, telemetry, service discovery, and HTTP resilience settings across the APIs. |
| `Contracts/` | Holds shared DTOs and contracts that cross service boundaries. |

The existing solution includes:

```
ClubEvents.slnx
├── src/
│   ├── Attendance.Api/       # Dylan — Attendance API
│   ├── Attendance.Data/
│   ├── Attendance.Domain/
│   ├── ClubEvents.Client/    # React frontend planned for Aspire
│   ├── Clubs.Api/            # Felipe — Club Registry API (port 5101)
│   ├── Clubs.Data/
│   ├── Clubs.Domain/
│   ├── Events.Api/           # Felipe — Event Planning API (port 5102)
│   ├── Events.Data/
│   ├── Events.Domain/
│   ├── Feedback.Domain/      # Jaden — Event Feedback
│   ├── Feedback.Data/
│   ├── Feedback.Api/         # Minimal API (port 5106)
│   ├── Feedback.Client/      # React client (port 5174)
│   ├── Profile.Api/          # Dylan — Profile API
│   ├── Profile.Data/
│   ├── Profile.Domain/
│   ├── Registration.Api/     # Dylan — Registration API
│   ├── Registration.Data/
│   ├── Registration.Domain/
│   ├── Venues.Domain/        # Jaden — Venue Booking
│   ├── Venues.Data/
│   ├── Venues.Api/           # Minimal API (port 5103)
│   └── Venues.Client/        # React client (port 5173)
├── tests/
│   ├── Attendance.IntegrationTests/
│   ├── Attendance.UnitTests/
│   ├── Clubs.IntegrationTests/
│   ├── Clubs.UnitTests/
│   ├── Events.IntegrationTests/
│   ├── Events.UnitTests/
│   ├── Feedback.Api.Tests/
│   ├── Feedback.UnitTests/
│   ├── Registration.IntegrationTests/
│   ├── Registration.UnitTests/
│   └── Venues.UnitTests/
└── database/
    ├── feedback/             # schema.sql + README
    └── venues/               # schema.sql + README
```

## Fictional sample data (Feedback.Api demo mode)

`DevelopmentFeedbackRepository` implements `IFeedbackRepository` with fixed, nonpersistent records. It does not read or seed a database or call other services.

| Event ID | Ratings | Count | Average | Counts for 1, 2, 3, 4, 5 |
|---|---|---|---|---|
| `11111111-1111-4111-8111-111111111111` | 5, 5, 3 | 3 | 13/3 | 0, 0, 1, 0, 2 |
| `22222222-2222-4222-8222-222222222222` | 1 | 1 | 1 | 1, 0, 0, 0, 0 |
| Any unknown valid UUID | none | 0 | null | 0, 0, 0, 0, 0 |

## Milestone 3 report and review evidence

- [Team architecture and reflection](docs/architecture-reflection.md) ([three-page PDF](output/pdf/milestone-3-team-report.pdf)).
- [Team security-review attestation and merge-process exception](docs/milestone-3-team-review.md).


## Milestone 4 Part 2 preparation

- [External-team review record and remaining requirements](docs/milestone-4-part-2-review.md)
- [Run the Milestone 4 profile/security demo](docs/run-milestone-4-demo.md)
- [Project Review procedure](.github/skills/project-review/SKILL.md)
- [Read-only Project Review agent](.github/agents/project-review.agent.md)

Part 2 review records: [Dylan — McGill](docs/milestone-4-part-2-review.md) and [Jaden — The Missing Piece](docs/milestone-4-part2-review.md).
