# Contracts

Shared request/response shapes for calls that cross a service boundary (M5-02, #104).

A service may reference this project. It must never reference another service's Domain, Data, or Api project,
DbContext, or repositories; `tests/Contracts.Tests` fails the build if it does.

Each type is the **consumer's view**: only the fields the calling service reads from the provider's response. The
provider keeps its own (often larger) response type, and `tests/Contracts.Tests` checks that the provider's real
response still deserializes into the shared contract with every field intact.

| Call | Route | Contract |
|---|---|---|
| Events → Clubs | `GET /clubs/{clubId}/organizers/{organizerId}/eligibility` | `Clubs.OrganizerEligibilityContract` |
| Registration → Events, Attendance → Events | `GET /events/{eventId}` | `Events.EventStatusContract` |
| Attendance → Registration | `GET /registrations/{registrationId}` | `Registration.RegistrationLookupContract` |
| Feedback → Attendance | `GET /attendance/{attendanceId}` | `Attendance.AttendanceRecordContract` |

Every call forwards the caller's bearer token (see `docs/milestone-4-contracts.md` §3). Nullable fields mark values
the consumer validates as present, so a missing field fails closed instead of defaulting.
