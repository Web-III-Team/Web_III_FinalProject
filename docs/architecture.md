# Milestone 5 Architecture

This document covers the local AppHost and the target Azure architecture for
[M5-06](https://github.com/Web-III-Team/Web_III_FinalProject/issues/108).
[M5-04](https://github.com/Web-III-Team/Web_III_FinalProject/issues/106)
tracks Azure ingress and database hosting.

## Local Aspire composition

`src/AppHost` starts the four React frontends, the seven APIs, and one
PostgreSQL database per service:

| Client resource | Project | Owner | Calls | Local URL |
|---|---|---|---|---|
| `client` | `src/ClubEvents.Client` | Dylan | Registration, Attendance, Profile | http://localhost:5175 |
| `venues-client` | `src/Venues.Client` | Jaden | Venues | http://localhost:5176 |
| `feedback-client` | `src/Feedback.Client` | Jaden | Feedback | http://localhost:5178 |
| `clubs-client` | `src/ClubsEvents.Client` | Felipe | Clubs, Events (Vite proxy locally) | http://localhost:5179 | Each API receives its own
connection string through an Aspire resource reference. The local setup
process applies the owned schemas before the APIs start, and a PostgreSQL
volume preserves each database across restarts. HTTP clients resolve their
dependencies by Aspire resource name instead of fixed local ports.

`ServiceDefaults` provides shared health checks, telemetry, and service
discovery configuration. `Contracts` holds DTOs that cross service boundaries.
Each service keeps a separate API, Data, and Domain project. An API uses its own
Domain and Data projects, and Data depends on its own Domain. Each service owns
its schema, migrations, and data access.

[Local validation and dashboard evidence](evidence/milestone-5/apphost-local.md)

## Target Azure deployment

Azure Container Registry stores the application images. Azure Container Apps
runs the four React frontends and one containerized app per API. Each frontend
is a small Node server (`dist/server.mjs`) that serves the built app and a
`/runtime-config.js` with only its public settings. Every API is called by a
browser client, so all seven have public HTTPS ingress, and each allows only
its own client's origin through CORS.

```mermaid
flowchart TB
    Browser["Browser"] -->|HTTPS| Clients
    AppHost["Aspire AppHost"] -->|Deployment model and image publishing| Registry
    AppHost -->|Deployment configuration| Apps
    Registry["Azure Container Registry"] -->|Application images| Apps

    subgraph Apps["Azure Container Apps environment"]
        subgraph Clients["React frontends"]
            Client["client · Registration & attendance (Dylan)"]
            VenuesClient["venues-client · Room booking (Jaden)"]
            FeedbackClient["feedback-client · Event feedback (Jaden)"]
            ClubsClient["clubs-client · Clubs & events (Felipe)"]
        end
        Client -->|HTTPS + CORS| Registration
        Client -->|HTTPS + CORS| Attendance
        Client -->|HTTPS + CORS| Profile
        VenuesClient -->|HTTPS + CORS| Venues
        FeedbackClient -->|HTTPS + CORS| Feedback
        ClubsClient -->|HTTPS + CORS| Clubs
        ClubsClient -->|HTTPS + CORS| Events
        subgraph APIs["API containers"]
            Clubs["Clubs API · Club registry"]
            Events["Events API · Event planning"]
            Registration["Registration API · Event sign-up"]
            Attendance["Attendance API · Check-in"]
            Venues["Venues API · Room booking"]
            Feedback["Feedback API · Event feedback"]
            Profile["Profile API · Profile pictures"]
        end
    end

    subgraph Data["Service-owned PostgreSQL databases"]
        ClubsDb[("Clubs DB")]
        EventsDb[("Events DB")]
        RegistrationDb[("Registration DB")]
        AttendanceDb[("Attendance DB")]
        VenuesDb[("Venues DB")]
        FeedbackDb[("Feedback DB")]
        ProfileDb[("Profile DB")]
    end

    Clubs --> ClubsDb
    Events --> EventsDb
    Registration --> RegistrationDb
    Attendance --> AttendanceDb
    Venues --> VenuesDb
    Feedback --> FeedbackDb
    Profile --> ProfileDb
```

Some business operations cross service boundaries over HTTP. Events checks
organizer eligibility with Clubs. Registration checks event information with
Events. Attendance checks event and registration information with their owning
services. Feedback verifies attendance with Attendance. Profile owns picture
metadata in its database and stores picture bytes separately in private object
storage.

## Before finalizing

- Update the diagram with the verified Azure database hosting and public ingress.
- Check that `docs/evidence/public-urls.md` contains the live HTTPS endpoints and
  confirm the teardown instructions against the deployed resources.
