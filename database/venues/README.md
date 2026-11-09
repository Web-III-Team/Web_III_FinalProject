# Venue Booking — Database Setup

## Supabase Setup (one-time)

1. Go to [supabase.com](https://supabase.com) and create a new project (or use the team's existing one).
2. In the SQL Editor, run `schema.sql` to create the `venues` schema, tables, RLS policies, and seed rooms.
3. Copy your project's **URL** and **anon key** from Settings → API.

## Local development

The API runs with an in-memory repository when `Venues:UseInMemory=true` in `appsettings.Development.json` — no database needed for local development or unit tests.

## Production connection string

Set in environment variables or user secrets (never in source code):

```
ConnectionStrings__VenuesDb=Host=db.yourproject.supabase.co;Port=5432;Database=postgres;Username=postgres;Password=YOUR_DB_PASSWORD;SSL Mode=Require;Trust Server Certificate=false
```

Add to `src/Venues.Api/` user secrets:
```
dotnet user-secrets set "ConnectionStrings:VenuesDb" "Host=..."
dotnet user-secrets set "Auth:Authority" "https://yourproject.supabase.co/auth/v1"
```

## EF Core Migrations

```bash
cd src/Venues.Api
dotnet ef migrations add InitialCreate --project ../Venues.Data --startup-project .
dotnet ef database update --project ../Venues.Data --startup-project .
```
