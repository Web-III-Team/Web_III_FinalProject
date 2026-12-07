# Milestone 5 Architecture

This document covers the local AppHost, the deployed Azure architecture and the
reasons the solution is split the way it is
([M5-06](https://github.com/Web-III-Team/Web_III_FinalProject/issues/108)).

## Local Aspire composition

`src/AppHost` starts the four React frontends, the seven APIs, and one
PostgreSQL database per service:

| Client resource | Project | Owner | Calls | Local URL |
|---|---|---|---|---|
| `client` | `src/ClubEvents.Client` | Dylan | Registration, Attendance, Profile | http://localhost:5175 |
| `venues-client` | `src/Venues.Client` | Jaden | Venues | http://localhost:5176 |
| `feedback-client` | `src/Feedback.Client` | Jaden | Feedback | http://localhost:5178 |
| `clubs-client` | `src/ClubsEvents.Client` | Felipe | Clubs, Events (Vite proxy locally) | http://localhost:5179 |

Each API receives its own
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

## Azure deployment

The application is deployed with `aspire deploy` to resource group `rg-webiii-m5`
in Canada Central: one Standard consumption Container Apps environment, one Azure
Container Registry holding eleven images, and one Azure Database for PostgreSQL
Flexible Server (Burstable B1ms) with a separate database and restricted login per
service. Connections require `SSL Mode=VerifyFull`, and the server only accepts
the Container Apps environment's exact outbound addresses.

| Frontend | Live URL |
|---|---|
| Registration, Attendance & Profile (Dylan) | https://client.orangerock-10e38b5d.canadacentral.azurecontainerapps.io/ |
| Clubs & Events (Felipe) | https://clubs-client.orangerock-10e38b5d.canadacentral.azurecontainerapps.io/ |
| Venues (Jaden) | https://venues-client.orangerock-10e38b5d.canadacentral.azurecontainerapps.io/ |
| Feedback (Jaden) | https://feedback-client.orangerock-10e38b5d.canadacentral.azurecontainerapps.io/ |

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

## Service boundaries and rationale

The split follows the business capabilities agreed in Milestone 1. Each service
is its own Domain, Data and Api project, runs as its own process and container,
and owns its database. No service references another service's projects,
DbContext or tables; `tests/Contracts.Tests` fails the build if one does.

| Service | Owns | Owner |
|---|---|---|
| Clubs | Clubs, their organizers and status, and who is eligible to organize | Felipe |
| Events | Event drafts, publishing and cancelling | Felipe |
| Registration | Each event's capacity and signup window, and sign-ups | Dylan |
| Attendance | Check-in sessions and attendance records | Dylan |
| Venues | Rooms and room bookings, including overlap rules | Jaden |
| Feedback | Ratings and comments tied to an attendance record, and event summaries | Jaden |
| Profile | Profile details and private profile pictures | Dylan and Jaden |

Data crosses a boundary only over HTTP, using the consumer-side types in
`src/Contracts`:

| Caller → owner | Question asked | Contract |
|---|---|---|
| Events → Clubs | Is this person allowed to organize for this club? | `OrganizerEligibilityContract` |
| Registration, Attendance → Events | Does this event exist, and is it published? | `EventStatusContract` |
| Attendance → Registration | Is this person registered for the event? | `RegistrationLookupContract` |
| Feedback → Attendance | Did this person actually attend? | `AttendanceRecordContract` |

Why split it this way:

- **One owner per capability.** Each member builds, tests and demos the
  services they own without waiting on anyone else's code.
- **Data stays with the rules that protect it.** Only Registration enforces
  capacity, only Venues enforces booking overlaps, only Feedback decides who
  may rate an event.
- **Independent deployment.** Each API is its own container with its own health
  probes, so one can be redeployed or scaled to zero without touching the others.

Trade-offs we accepted:

- **Four frontends instead of one.** Each member owns their UI end to end, but
  users visit a separate site per area. A single shell app would feel like one
  product but would put every member's work into one codebase.
- **Synchronous HTTP between services.** Attendance can't check someone in if
  Events or Registration is down. Events or messaging would decouple them, at
  the cost of more infrastructure.
- **One PostgreSQL server, seven databases.** Separate logins keep each service
  out of the others' data, and one server keeps the student-credit cost low.
  Separate servers would isolate load and failures further.
- **Per-instance upload limit.** Profile's rate limit lives in memory, so Profile
  runs as a single replica. Scaling out would need a shared store such as Redis.

## Teardown

After grading, delete the resource group: `az group delete --name rg-webiii-m5`,
or delete it in the Azure Portal. Full steps, including the database firewall
rules and anything outside the group, are in
[the deployment runbook](milestone-5-azure-deploy.md#teardown).
