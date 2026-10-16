# John Abbott Club Events — Milestone 1

Architecture and requirements for the full planned Milestone 1. Based on [Milestone 1](../Milestone%201%20-%20SOA%20Foundation.md) and [Project Overview](../Project%20Overview.md).

**Issue #1 scope revision, approved 2026-10-08:** the current assignment demonstrates the AI-assisted workflow through one development-only Feedback summary endpoint. Summary logic, repository models/interfaces, a deterministic sample repository, the GET endpoint, Swagger, and its Development/explicit-opt-in startup guard are implemented. Live Supabase integration, database permissions verification, database TLS verification, and database-unavailable HTTP behavior are deferred. Existing database work is preserved. Samples are fictional and nonpersistent, never a fallback for failed database access. The six-service design below remains future scope; Milestone 1 is not complete. See [the current plan and review history](docs/feedback-summary-plan.md).

## Scope and team

Organizers create events and book rooms. Students register, attend, and leave feedback. Use six independently runnable .NET Minimal APIs, Swagger, and a Supabase-hosted PostgreSQL database.

| Owner | Service | Owns | Main rules |
|---|---|---|---|
| Felipe | Club Registry | Clubs and organizer assignments | Unique club names; no duplicate organizers; active/inactive clubs |
| Felipe | Event Planning | Event details and draft/published/cancelled status | Valid times; active club and assigned organizer; only drafts editable |
| Jaden | Venue Booking | Rooms and room bookings | No overlapping bookings; attendance within room capacity |
| Jaden | Event Feedback | Ratings, comments, and summaries | Rating 1–5; one submission per attendance record; attendance must match event |
| Dylan | Registration | Signup limits, registration windows, and registrations | No duplicate active signup; no overbooking; registration must be open |
| Dylan | Attendance | Check-in sessions and attendance records | Session open; active registration for this event; no duplicate check-in |

Registration reserves a place; Attendance records actual participation; Feedback evaluates the experience. Each service accesses only its own data. No frontend, payments, messaging, or automatic cancellation across services in this milestone.

## Service diagram

Each API box is a separate service boundary. Labeled arrows between APIs are REST requests.

```mermaid
flowchart LR
    O[Organizer via Swagger] --> C[Club Registry API]
    O --> E[Event Planning API]
    O --> V[Venue Booking API]
    O --> R[Registration API]
    S[Student via Swagger] --> R
    S --> F[Feedback API]
    T[Staff via Swagger] --> A[Attendance API]
    E -->|Check club and organizer| C
    R -->|Check published event| E
    A -->|Check active registration| R
    F -->|Check attendance| A
    subgraph DB[Supabase PostgreSQL — separate owned schemas]
        CD[(clubs)]
        ED[(events)]
        VD[(venues)]
        RD[(registration)]
        AD[(attendance)]
        FD[(feedback)]
    end
    C --> CD
    E --> ED
    V --> VD
    R --> RD
    A --> AD
    F --> FD
```

Event Planning checks club eligibility when creating/publishing. Registration checks publication when configuring signups. Attendance checks registration when checking in. Feedback checks attendance when submitting. If a required API is unavailable, return `503` and save nothing. Existing local reads continue to work.

Room bookings accept an event reference without calling Event Planning. Organizers manually keep room times and signup limits consistent with the event. Event cancellation does not automatically cancel bookings or registrations.

## Database and encryption

**Confirmed:** Supabase hosts PostgreSQL. Use one schema per service, with database access restricted to that schema. No cross-service table queries or foreign keys; use REST for checks. Keep credentials outside source control.

**Confirmed encryption scope:** TLS for connections: HTTPS between Swagger/clients and APIs, HTTPS between APIs, and TLS with certificate validation for PostgreSQL connections to Supabase. This is encryption in transit, not client-side end-to-end encryption. Configure trusted development certificates for local HTTPS.

The diagram uses schema prefixes. Relationships are local foreign keys; external IDs are references only. UUIDs identify records; timestamps are UTC. Student/organizer IDs are fictional demo identities.

```mermaid
erDiagram
    CLUBS_CLUB ||--o{ CLUBS_ORGANIZER : has
    VENUES_ROOM ||--o{ VENUES_BOOKING : reserves
    REGISTRATION_EVENT ||--o{ REGISTRATION_SIGNUP : accepts
    ATTENDANCE_SESSION ||--o{ ATTENDANCE_RECORD : records

    CLUBS_CLUB {
        uuid id PK
        string name
        string normalized_name UK
        boolean is_active
    }
    CLUBS_ORGANIZER {
        uuid club_id PK,FK
        uuid organizer_id PK
    }
    EVENTS_EVENT {
        uuid id PK
        uuid club_id "external: Club Registry"
        uuid organizer_id "demo identity"
        string title
        string description
        datetime starts_at
        datetime ends_at
        string status
    }
    VENUES_ROOM {
        uuid id PK
        string name UK
        int capacity
    }
    VENUES_BOOKING {
        uuid id PK
        uuid room_id FK
        uuid event_id "external: Event Planning"
        datetime starts_at
        datetime ends_at
        int expected_attendees
        string status
    }
    REGISTRATION_EVENT {
        uuid event_id PK "external: Event Planning"
        int capacity
        datetime opens_at
        datetime closes_at
    }
    REGISTRATION_SIGNUP {
        uuid id PK
        uuid event_id FK
        uuid student_id "demo identity"
        string status
        datetime created_at
    }
    ATTENDANCE_SESSION {
        uuid event_id PK "external: Event Planning"
        string status
        datetime opened_at
        datetime closed_at "nullable"
    }
    ATTENDANCE_RECORD {
        uuid id PK
        uuid event_id FK
        uuid registration_id UK "external: Registration"
        datetime checked_in_at
    }
    FEEDBACK_SUBMISSION {
        uuid id PK
        uuid event_id "external: Event Planning"
        uuid attendance_id UK "external: Attendance"
        int rating
        string comment "optional; maximum 1000 characters"
        datetime submitted_at
    }
```

Enforce unique active signup per event/student, unique attendance per registration, and unique feedback per attendance record. Use transactions to prevent simultaneous bookings/signups exceeding availability. Back-to-back room bookings are allowed. Calculate feedback averages from submissions.

## Repository interfaces

Flow: **API endpoint / DTO → business service → repository interface → Supabase PostgreSQL**.

Business services validate rules; repository implementations handle storage and transactions. Inject interfaces using dependency injection. REST calls use separate HTTP clients, not another service's repository. These are design signatures; entity types will be defined during implementation.

```csharp
// Design only. Each interface and its types belong to its owning service.
public interface IClubRepository
{
    Task<Club?> GetAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<Club>> ListAsync(CancellationToken ct);
    Task<bool> NameExistsAsync(string normalizedName, CancellationToken ct);
    Task<bool> TryAddAsync(Club club, CancellationToken ct);
    Task<bool> TryAddOrganizerAsync(Guid clubId, Guid organizerId, CancellationToken ct);
    Task<bool> HasOrganizerAsync(Guid clubId, Guid organizerId, CancellationToken ct);
    Task UpdateAsync(Club club, CancellationToken ct);
}

public interface IEventRepository
{
    Task<Event?> GetAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<Event>> ListAsync(string? status, CancellationToken ct);
    Task AddAsync(Event item, CancellationToken ct);
    Task UpdateAsync(Event item, CancellationToken ct);
}

public enum BookingWriteResult { Created, Overlap, RoomNotFound }
public interface IVenueRepository
{
    Task<IReadOnlyList<Room>> ListRoomsAsync(CancellationToken ct);
    Task<Room?> GetRoomAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<VenueBooking>> GetOverlappingAsync(
        Guid roomId, DateTimeOffset start, DateTimeOffset end, CancellationToken ct);
    Task<VenueBooking?> GetBookingAsync(Guid id, CancellationToken ct);
    Task<BookingWriteResult> TryReserveAsync(VenueBooking booking, CancellationToken ct);
    Task CancelAsync(Guid bookingId, CancellationToken ct);
}

public enum SignupWriteResult { Created, Duplicate, Full, Closed, EventNotConfigured }
public interface IRegistrationRepository
{
    Task<RegistrationEvent?> GetEventAsync(Guid eventId, CancellationToken ct);
    Task<bool> TryAddEventAsync(RegistrationEvent settings, CancellationToken ct);
    Task<Registration?> GetAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<Registration>> ListAsync(Guid eventId, CancellationToken ct);
    Task<SignupWriteResult> TryRegisterAsync(Registration signup, CancellationToken ct);
    Task CancelAsync(Guid registrationId, CancellationToken ct);
}

public enum CheckInWriteResult { Created, Duplicate, Closed, SessionNotFound }
public interface IAttendanceRepository
{
    Task<CheckInSession?> GetSessionAsync(Guid eventId, CancellationToken ct);
    Task<bool> TryOpenSessionAsync(CheckInSession session, CancellationToken ct);
    Task<AttendanceRecord?> GetRecordAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<AttendanceRecord>> ListAsync(Guid eventId, CancellationToken ct);
    Task<CheckInWriteResult> TryCheckInAsync(AttendanceRecord record, CancellationToken ct);
    Task CloseSessionAsync(Guid eventId, CancellationToken ct);
}

public interface IFeedbackRepository
{
    Task<Feedback?> GetAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<Feedback>> ListForEventAsync(Guid eventId, CancellationToken ct);
    Task<bool> TryAddAsync(Feedback feedback, CancellationToken ct);
}
```

Boolean `Try` results mean success or duplicate, not database failure. Typed write results describe conflicts. Transactional operations must recheck availability/window/session state before writing. Business rules stay in the business/domain layer; repositories coordinate their atomic enforcement. Repeated cancellation/closure is harmless.

## Initial REST contracts

IDs below are UUID placeholders. Creation returns `201`; reads/actions return `200`. Invalid fields return `400`, missing resources `404`, business conflicts `409`, and unavailable dependencies `503`.

| Service | Minimum endpoints | Request → response example |
|---|---|---|
| Clubs | `POST /clubs`; `GET /clubs/{id}`; `POST /clubs/{id}/organizers`; `PATCH /clubs/{id}/status`; `GET /clubs/{id}/organizers/{organizerId}/eligibility` | Create: `{name}` → `{id,name,isActive}`. Eligibility: → `{clubId,organizerId,isActive,isOrganizer}` |
| Events | `POST /events`; `GET /events/{id}`; `POST /events/{id}/publish`; `POST /events/{id}/cancel` | `{clubId,organizerId,title,description,startsAt,endsAt}` → same fields plus `{id,status}` |
| Venues | `GET /rooms`; `POST /venue-bookings`; `GET /venue-bookings/{id}`; `POST /venue-bookings/{id}/cancel` | `{roomId,eventId,startsAt,endsAt,expectedAttendees}` → same fields plus `{id,status}` |
| Registration | `POST /registration-events`; `POST /registrations`; `GET /registrations/{id}`; `POST /registrations/{id}/cancel` | Setup: `{eventId,capacity,opensAt,closesAt}` → same fields. Signup: `{eventId,studentId}` → `{id,eventId,studentId,status,createdAt}` |
| Attendance | `POST /check-in-sessions`; `POST /check-in-sessions/{eventId}/check-ins`; `GET /attendance/{id}`; `POST /check-in-sessions/{eventId}/close` | Session: `{eventId}` → `{eventId,status,openedAt,closedAt}`. Check-in: `{registrationId}` → `{id,eventId,registrationId,checkedInAt}` |
| Feedback | `POST /feedback`; `GET /feedback/{id}`; `GET /events/{eventId}/feedback-summary` | `{eventId,attendanceId,rating,comment}` → same fields plus `{id,submittedAt}`. Summary: → `{eventId,responseCount,averageRating,ratingCounts}` |

The table shows field shapes, not literal JSON. Feedback example:

```json
{"eventId":"11111111-1111-4111-8111-111111111111","attendanceId":"22222222-2222-4222-8222-222222222222","rating":5,"comment":"Useful workshop"}
```

The planned submission response includes those fields, a generated `id`, and `submittedAt`; submission is not implemented. The implemented sample summary returns all five string keys `"1"` through `"5"` in `ratingCounts`, whose counts total `responseCount`, and an unrounded mean. Empty/unknown-event summaries return count `0`, average `null`, and five zero counts. Malformed/all-zero summary event IDs return `400 / invalid_event_id`. Comments are optional, maximum 1000 characters.

Use consistent error bodies, for example:

```json
{"status":409,"title":"Feedback already submitted","code":"duplicate_feedback"}
```

Other examples: invalid rating → `400 / invalid_rating`; missing attendance → `404 / attendance_not_found`; full event → `409 / event_full`; stopped dependency → `503 / dependency_unavailable`.

## Structure, startup, and demonstration

One solution containing six API projects under `src/`. Each project has `Contracts`, `Domain`, `Application`, `Repositories`, and `Infrastructure` folders. No references to other API projects.

Assign separate ports: Clubs 5101, Events 5102, Venues 5103, Registration 5104, Attendance 5105, Feedback 5106. Startup documentation must list the .NET SDK, Supabase setup, credentials configuration, dependency URLs, seed data, individual run commands, and Swagger URLs. Include local HTTPS certificate setup and validated TLS database connection settings.

Each API must start with other APIs stopped. Demonstrate local reads and operations independently; use clearly documented development substitutes for dependency-backed writes, then demonstrate actual REST integration separately. Show `503` without a write when a dependency is stopped in normal mode. Supabase must remain reachable.

Combined Swagger demo: create club/organizer → create event → book room → publish → configure registration → register student → open check-in → record attendance → submit feedback. Include a duplicate rejection, booking conflict, and full-event rejection.

## Assignment checklist

| Required deliverable | Output / owner |
|---|---|
| Two independently runnable services per member | Six API projects; A/B/C own two each |
| Business logic separate from data access | Business services + repository interfaces/implementations; each owner |
| Initial request/response contracts and source code | DTOs, endpoints, Swagger; each owner |
| Context diagram and boundary explanations | This document; A coordinates |
| Local startup instructions | Verified commands/configuration; all contribute, B coordinates database setup |
| Independent-service demonstration | Recorded results/screenshots for each API; C coordinates |
| Short trade-off/risk reflection | All: shared database availability, manual cross-service consistency, dependency failures |

The repository interfaces and database diagram are team-requested design aids; the assignment does not explicitly mandate those formats. Full six-service implementation, verified startup instructions, and combined demonstration evidence remain outstanding. The smaller issue #1 implementation status is recorded at the top of this document.

The Feedback project uses .NET 10. Team member names and the remaining full-Milestone implementation are future work; issue #1 is limited to the development-only demonstration described above.

