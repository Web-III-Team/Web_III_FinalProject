# Milestone 5 Architecture

This draft describes the target for [M5-06](https://github.com/Web-III-Team/Web_III_FinalProject/issues/108).
The solution already contains the seven API projects shown below. The
[AppHost](https://github.com/Web-III-Team/Web_III_FinalProject/issues/105)
and [Azure deployment](https://github.com/Web-III-Team/Web_III_FinalProject/issues/106)
will establish the final resource names, ingress, and database hosting.

## Local Aspire composition

`src/AppHost` will start the React frontend in `src/ClubEvents.Client`, the
seven APIs, and one PostgreSQL database per service. Each API receives its own
connection string through an Aspire resource reference. Local database data
will persist across restarts. Service-to-service HTTP clients resolve their
dependencies by Aspire resource name instead of fixed local ports.

`ServiceDefaults` provides shared health checks, telemetry, and service
discovery configuration. `Contracts` holds DTOs that cross service boundaries.
Each service keeps a separate API, Data, and Domain project. An API uses its own
Domain and Data projects, and Data depends on its own Domain. Each service owns
its schema, migrations, and data access.

## Target Azure deployment

Azure Container Registry stores the application images. Azure Container Apps
runs the React frontend and one containerized app per API. Only endpoints needed
by the browser or live demo will receive public HTTPS ingress.

```mermaid
flowchart TB
    Browser["Browser"] -->|HTTPS| Client
    AppHost["Aspire AppHost"] -->|Deployment model and image publishing| Registry
    AppHost -->|Deployment configuration| Apps
    Registry["Azure Container Registry"] -->|Application images| Apps

    subgraph Apps["Azure Container Apps environment"]
        Client["React frontend"]
        Client -->|HTTPS to browser-facing APIs| APIs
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

- Confirm the final AppHost project path, health checks, and standalone API command
  against the merged AppHost.
- Update the diagram with the verified Azure database hosting and public ingress.
- Check that `docs/evidence/public-urls.md` contains the live HTTPS endpoints and
  confirm the teardown instructions against the deployed resources.
