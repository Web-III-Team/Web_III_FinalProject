# John Abbott Club Events — Web III Final Project

Six microservices for managing club events at John Abbott College.

## Milestone 3 Services (Jaden Mayoff)

| Service | Port | Branch | PR |
|---|---|---|---|
| **Venue Booking** | 5103 (HTTPS) | `jaden/venue-booking` | [#5](https://github.com/Web-III-Team/Web_III_FinalProject/pull/5) |
| **Event Feedback** | 5106 (HTTPS) | `jaden/event-feedback` | [#6](https://github.com/Web-III-Team/Web_III_FinalProject/pull/6) |

Both services target the `Milestone3` branch.

---

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) (10.0.x)
- [Node.js 20+](https://nodejs.org/) and npm (for React clients)
- A [Supabase](https://supabase.com/) project (for auth + database in production)

---

## Quick Start — Development (In-Memory, No Database Needed)

Both services ship with an in-memory repository mode that requires no database connection.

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

**Venues Client (port 5173):**

```sh
cd src/Venues.Client
cp .env.example .env.local   # fill in VITE_SUPABASE_URL and VITE_SUPABASE_ANON_KEY
npm install
npm run dev
```

**Feedback Client (port 5174):**

```sh
cd src/Feedback.Client
cp .env.example .env.local   # fill in VITE_FEEDBACK_API_URL, VITE_SUPABASE_URL, VITE_SUPABASE_ANON_KEY
npm install
npm run dev
```

> **Note:** The public summary page (`/summary`) works without signing in. All other pages require a Supabase OAuth login (Google or Microsoft).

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

See [`docs/architecture-reflection.md`](docs/architecture-reflection.md) for a detailed write-up covering:

- Layered architecture decisions (Domain → Data → Api → Client)
- Work division across team members
- AI agent acceleration and manual corrections
- Human validation gate effectiveness

---

## Solution Structure

```
ClubEvents.slnx
├── src/
│   ├── Feedback.Domain/      # Domain entities, interfaces
│   ├── Feedback.Data/        # EF Core, repositories
│   ├── Feedback.Api/         # Minimal API (port 5106)
│   ├── Feedback.Client/      # React client (port 5174)
│   ├── Venues.Domain/        # Domain entities, interfaces
│   ├── Venues.Data/          # EF Core, repositories
│   ├── Venues.Api/           # Minimal API (port 5103)
│   └── Venues.Client/        # React client (port 5173)
├── tests/
│   ├── Feedback.Api.Tests/   # Legacy integration tests
│   ├── Feedback.UnitTests/   # Domain + repository + endpoint tests
│   └── Venues.UnitTests/     # Domain + repository + endpoint tests
└── database/
    ├── feedback/             # schema.sql + README
    └── venues/               # schema.sql + README
```
