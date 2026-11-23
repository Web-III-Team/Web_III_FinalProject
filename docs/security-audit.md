# Milestone 4 security audit

Audited milestone revision [`48967e5`](https://github.com/Web-III-Team/Web_III_FinalProject/commit/48967e51ba8f4c985643146cb9191b046b65d1ed) for [M4-06](https://github.com/Web-III-Team/Web_III_FinalProject/issues/38), including [endpoint inventory](https://github.com/Web-III-Team/Web_III_FinalProject/issues/63) and [audit report](https://github.com/Web-III-Team/Web_III_FinalProject/issues/66). The reference is the [Milestone 4 contract](milestone-4-contracts.md#2-authorization-matrix-43). The inventory covers 41 application routes across seven services, of which 35 require bearer authentication and six explicitly allow anonymous access. Development Swagger and CORS preflight are listed below.

## Effective policies

`Member` means `student`, `organizer`, or `staff` in the validated token's top-level `user_role` claim. All named policies require authentication. An invalid or missing bearer token receives 401 on protected routes. An authenticated caller failing a policy receives 403. Handler and repository checks can return their own status after authorization.

| Service | Named policies and claims | Fallback for routes without authorization metadata |
|---|---|---|
| Clubs | `ClubsRead` requires Member and a nonblank `sub`. `ClubsAdmin` requires staff and a nonblank `sub`. | None. Every mapped route has an explicit policy or anonymous metadata. [Policy](../src/Clubs.Api/Security/ApiSecurity.cs#L63) |
| Events | `EventsRead` requires Member and a nonblank `sub`. `EventsWrite` requires organizer or staff and a nonblank `sub`. Business handlers also parse an actor GUID. | None. Every mapped route has an explicit policy or anonymous metadata. [Policy](../src/Events.Api/Security/ApiSecurity.cs#L63) |
| Registration | `registration.access`, `registration.read`, and `registration.write` require Member. `registration.manage` requires organizer or staff. All require exactly one allowed role and one nonempty GUID `sub`. | Member with the same role and subject requirements. [Policy](../src/Registration.Api/Security/ServiceSecurity.cs#L62) |
| Attendance | `attendance.access` and `attendance.read` require Member. `attendance.manage` and `attendance.write` require organizer or staff. All require exactly one allowed role and one nonempty GUID `sub`. | Member with the same role and subject requirements. [Policy](../src/Attendance.Api/Security/ServiceSecurity.cs#L62) |
| Venues | `AuthenticatedRead` requires Member. `OrganizerWrite` requires organizer or staff. Neither named policy requires a `sub`. | Authenticated Member. [Policy](../src/Venues.Api/Program.cs#L56) |
| Feedback | `AuthenticatedRead` and `StudentSubmit` both require Member. The submit handler derives the student GUID from exactly one `sub`. The application service denies an invalid or empty identity before attendance verification. | Authenticated Member. [Policy](../src/Feedback.Api/Program.cs#L56), [submit check](../src/Feedback.Api/Application/FeedbackService.cs#L28) |
| Profile | The route group inherits `ProfileOwner`. It requires exactly one nonempty GUID `sub` equal to the route GUID. Any role or no role can qualify. | Authenticated with exactly one nonempty GUID `sub`. The fallback does not compare a route ID. [Policy and owner handler](../src/Profile.Api/Security/ProfileSecurity.cs#L57) |

## Route inventory

The following paths preserve route constraints from source. “None” in the last column means the named policy is the only caller authorization gate. Ordinary domain validation still applies.

### Clubs

Sources include the [host](../src/Clubs.Api/Program.cs#L82), [club endpoints](../src/Clubs.Api/Endpoints/ClubEndpoints.cs#L12), and [management endpoints](../src/Clubs.Api/Endpoints/ClubManagementEndpoints.cs#L10).

| Method and route | Effective policy | Ownership or additional authorization check |
|---|---|---|
| `GET /health` | Public, `AllowAnonymous` | Liveness |
| `GET /access` | `ClubsRead` | None. Identity and permissions probe |
| `POST /access` | `ClubsAdmin` | None. Permissions probe without a write |
| `POST /clubs` | `ClubsAdmin` | None |
| `GET /clubs/{id}` | `ClubsRead` | None |
| `POST /clubs/{id}/organizers` | `ClubsAdmin` | None. Staff can assign organizers |
| `PATCH /clubs/{id}/status` | `ClubsAdmin` | None. Staff can change club status |
| `GET /clubs/{id}/organizers/{organizerId}/eligibility` | `ClubsRead` | None. Reports the named organizer's eligibility without requiring that the caller be that organizer |

### Events

Sources include the [host](../src/Events.Api/Program.cs#L86), [event endpoints](../src/Events.Api/Endpoints/EventEndpoints.cs#L14), [lifecycle endpoints](../src/Events.Api/Endpoints/EventLifecycleEndpoints.cs#L12), [event application service](../src/Events.Api/Application/EventService.cs#L54), and [lifecycle service](../src/Events.Api/Application/EventLifecycleService.cs#L17).

| Method and route | Effective policy | Ownership or additional authorization check |
|---|---|---|
| `GET /health` | Public, `AllowAnonymous` | Liveness |
| `GET /access` | `EventsRead` | None. Identity and permissions probe |
| `POST /access` | `EventsWrite` | None. Permissions probe without a write |
| `POST /events` | `EventsWrite` | Caller GUID equals request `organizerId`. Clubs checks that the club is active and the actor is an eligible organizer using the forwarded caller token |
| `GET /events/{id}` | `EventsRead` | Requires a valid actor GUID. Published events are readable by members. Other statuses require the owning organizer or staff |
| `PUT /events/{id}` | `EventsWrite` | Caller GUID equals stored organizer ID. Staff has no ownership override. The event must be an editable draft |
| `POST /events/{id}/publish` | `EventsWrite` | Owning organizer. Rechecks club eligibility with the forwarded token before publication |
| `POST /events/{id}/cancel` | `EventsWrite` | Owning organizer, including an idempotent retry |

### Registration

Sources include [endpoint wiring](../src/Registration.Api/Program.cs#L54), [settings service](../src/Registration.Api/Services/RegistrationSettingsService.cs#L15), [registration service](../src/Registration.Api/Services/EventRegistrationService.cs#L8), and [EF](../src/Registration.Data/Repositories/EfEventRegistrationRepository.cs#L50) and [in-memory](../src/Registration.Data/Repositories/InMemoryEventRegistrationRepository.cs#L30) cancellation checks.

| Method and route | Effective policy | Ownership or additional authorization check |
|---|---|---|
| `GET /health` | Public, `AllowAnonymous` | Liveness |
| `GET /access` | `registration.access` | None. Identity and permissions probe |
| `POST /registration-events` | `registration.manage` | Events must confirm the identified event is published. The request forwards the caller's bearer token. There is no additional event-owner check |
| `GET /registration-events/{eventId:guid}` | `registration.read` | None |
| `POST /registrations` | `registration.write` | Student ID is the validated caller's `sub` and the request supplies the event ID |
| `GET /registrations/{id:guid}` | `registration.read` | Owner or organizer/staff. Ownership currently compares the raw `sub` with the stored GUID's string form (F11) |
| `POST /registrations/{id:guid}/cancel` | `registration.write` | Repository matches both registration ID and parsed caller GUID. A different caller gets 404. No organizer/staff override |

### Attendance

Sources include [endpoint wiring](../src/Attendance.Api/Program.cs#L57), [session service](../src/Attendance.Api/Services/CheckInSessionService.cs#L13), and [attendance service](../src/Attendance.Api/Services/AttendanceService.cs#L13).

| Method and route | Effective policy | Ownership or additional authorization check |
|---|---|---|
| `GET /health` | Public, `AllowAnonymous` | Liveness |
| `GET /access` | `attendance.access` | None. Identity and permissions probe |
| `POST /check-in-sessions` | `attendance.manage` | Events must confirm the identified event is published. The request forwards the caller's bearer token. There is no additional event-owner check |
| `GET /check-in-sessions/{eventId:guid}` | `attendance.read` | None |
| `POST /check-in-sessions/{eventId:guid}/close` | `attendance.manage` | None |
| `POST /check-in-sessions/{eventId:guid}/check-ins` | `attendance.write` | Registration lookup forwards the caller's token. The response must match the registration and event IDs and identify an active registration with a nonempty student GUID. The saved student ID comes from Registration |
| `GET /attendance/{id:guid}` | `attendance.read` | Owner or organizer/staff. Ownership currently compares the raw `sub` with the stored GUID's string form (F11) |

### Venues

Sources include [endpoint wiring](../src/Venues.Api/Program.cs#L143) and the [booking service](../src/Venues.Api/Services/VenueBookingService.cs#L22).

| Method and route | Effective policy | Ownership or additional authorization check |
|---|---|---|
| `GET /rooms` | `AuthenticatedRead` | None |
| `POST /venue-bookings` | `OrganizerWrite` | None. Validates room, schedule and capacity |
| `GET /venue-bookings/{id:guid}` | `AuthenticatedRead` | None |
| `POST /venue-bookings/{id:guid}/cancel` | `OrganizerWrite` | None. Any caller permitted by the policy may cancel a booking |

### Feedback

Sources include [endpoint wiring](../src/Feedback.Api/Program.cs#L150), the [application service](../src/Feedback.Api/Application/FeedbackService.cs#L28), and the [Attendance verifier](../src/Feedback.Api/Integration/AttendanceVerifier.cs#L48).

| Method and route | Effective policy | Ownership or additional authorization check |
|---|---|---|
| `POST /feedback` | `StudentSubmit` | Attendance must confirm the supplied record ID, event ID, and caller GUID. The verifier forwards the caller's token. Development alone permits the explicit `Feedback:AllowUnverifiedAttendance` opt-in after the normal caller GUID and role checks |
| `GET /feedback/{id:guid}` | `AuthenticatedRead` | None. The record response includes attendance ID, rating and comment (F6) |
| `GET /events/{eventId}/feedback-summary` | Public, `AllowAnonymous` | Intentional aggregate-only response with no individual feedback or comments. Handler validates the event GUID |

### Profile

Sources include [health](../src/Profile.Api/Program.cs#L97), the [route group](../src/Profile.Api/Endpoints/ProfileEndpoints.cs#L24), and the [owner handler](../src/Profile.Api/Security/ProfileSecurity.cs#L87).

| Method and route | Effective policy | Ownership or additional authorization check |
|---|---|---|
| `GET /health` | Public, `AllowAnonymous` | Liveness |
| `GET /profiles/{userId:guid}` | Inherited `ProfileOwner` | Principal's GUID must match the route before profile metadata is read |
| `PUT /profiles/{userId:guid}/picture` | Inherited `ProfileOwner` | Same check before multipart processing, image validation or writes |
| `GET /profiles/{userId:guid}/picture` | Inherited `ProfileOwner` | Same check before reading or returning private image bytes. Staff has no ownership override |

### Infrastructure

| Method and route | Scope | Effective policy |
|---|---|---|
| `GET /swagger/v1/swagger.json` and `GET /swagger`, `/swagger/index.html`, and Swagger UI assets | All seven API hosts, Development only | Swagger middleware serves the document and UI without requiring bearer auth. In Clubs and Events it runs after authorization and those hosts have no fallback. In the other five it runs before authorization. Swagger security declarations describe how to call the APIs |
| `OPTIONS` CORS preflight on browser-facing API routes | Registration, Attendance, Venues, Feedback and Profile | CORS middleware runs before authorization and handles requests from the configured origins. The subsequent application request still needs its own policy. Clubs and Events have no API-side CORS middleware |

The separate `Feedback.Demo` sample host is outside the seven-service API inventory.

## Findings and disposition

Fixed means the baseline defect has a merged correction at the audited revision. Deferred identifies a remaining gap and where it belongs.

| ID | Status | Finding and evidence |
|---|---|---|
| F1 | Fixed | Registration forwards the caller token to Events and handles provider denial before persisting settings. [Implementation](../src/Registration.Api/Services/RegistrationSettingsService.cs#L27), [offline tests](../tests/Registration.IntegrationTests/EventPlanningSecurityTests.cs#L15) |
| F2 | Fixed | Attendance forwards the caller token to Events and handles provider denial before creating a session. [Implementation](../src/Attendance.Api/Services/CheckInSessionService.cs#L24), [offline tests](../tests/Attendance.IntegrationTests/EventPlanningSecurityTests.cs#L15) |
| F3 | Fixed | Feedback forwards the token, enforces matching attendance/event/student, and fails closed outside the explicit Development opt-in. [Client and verifier](../src/Feedback.Api/Integration/AttendanceVerifier.cs#L48), [environment gate](../src/Feedback.Api/Program.cs#L88), [contract tests](../tests/Feedback.ContractTests/FeedbackSubmitWithAttendanceTests.cs) |
| F4 | Fixed | Venues reads require a recognized member role. [Policy](../src/Venues.Api/Program.cs#L66), [role tests](../tests/Venues.UnitTests/Api/VenueEndpointTests.cs#L88) |
| F5 | Fixed | Venues and Feedback gained authenticated Member fallbacks. Registration, Attendance and Profile also have fallbacks. [Venues](../src/Venues.Api/Program.cs#L56), [Feedback](../src/Feedback.Api/Program.cs#L56) |
| F5 | Deferred | Clubs and Events still lack fallback authorization. All current routes were verified to have explicit policies or public metadata. Adding default protection and confirming the intended Swagger/liveness behavior calls for a separate implementation and test change. [Clubs](../src/Clubs.Api/Security/ApiSecurity.cs#L63), [Events](../src/Events.Api/Security/ApiSecurity.cs#L63) |
| F6 | Deferred | Member access to individual feedback follows the current matrix and has no ownership or moderation restriction. Feedback retains an attendance ID and free-text comment. Restricting these records needs a team decision on the reader policy and how to establish ownership since Feedback does not store a student ID. [Route](../src/Feedback.Api/Program.cs#L179), [data model](../src/Feedback.Domain/Entities/FeedbackSubmission.cs#L5) |
| F7 | Fixed | Registration, Attendance, Venues, Feedback and Profile have `UserSecretsId` declarations. [Registration](../src/Registration.Api/Registration.Api.csproj#L6), [Attendance](../src/Attendance.Api/Attendance.Api.csproj#L6), [Venues](../src/Venues.Api/Venues.Api.csproj#L9), [Feedback](../src/Feedback.Api/Feedback.Api.csproj#L9), [Profile](../src/Profile.Api/Profile.Api.csproj#L8) |
| F7 | Deferred | Clubs and Events have no `UserSecretsId`. Their settings can be supplied using the normal environment configuration. Adding per-service IDs is separate configuration work. [Clubs](../src/Clubs.Api/Clubs.Api.csproj), [Events](../src/Events.Api/Events.Api.csproj) |
| F8 | Fixed | Venues and Feedback apply the configured-origin CORS policies. Their preflight tests check that an allowed origin gets the header and an unknown origin does not. [Venues tests](../tests/Venues.UnitTests/Api/VenueAuthenticationTests.cs#L81), [Feedback tests](../tests/Feedback.UnitTests/Api/FeedbackAuthenticationTests.cs#L83) |
| F9 | Deferred | Attendance's Registration lookup still permits localhost HTTP outside Development and Testing. The Event Planning lookup already restricts the HTTP exception to local development and testing. Track the Registration transport discrepancy in [#70](https://github.com/Web-III-Team/Web_III_FinalProject/issues/70). [Registration lookup](../src/Attendance.Api/Services/AttendanceService.cs#L18), [Event Planning guard](../src/Attendance.Api/Services/CheckInSessionService.cs#L17) |
| F10 | Deferred | Two caller-visible dependency outcomes differ from §3.1. Events classifies Clubs 401/403 as unavailable (503). Attendance maps a decoded but mismatched registration body to 409 `registration_ineligible`. Invalid JSON returns 503. Both paths reject the write. Clarify the status contract in [#67](https://github.com/Web-III-Team/Web_III_FinalProject/issues/67) and [#70](https://github.com/Web-III-Team/Web_III_FinalProject/issues/70). [Events adapter](../src/Events.Api/Integration/HttpClubEligibilityClient.cs#L20), [Attendance service](../src/Attendance.Api/Services/AttendanceService.cs#L30) |
| F11 | Deferred | Registration and Attendance record reads authorize a GUID subject and then compare its original text with a stored GUID's canonical string. An equivalent GUID represented differently can deny its owner. Compare parsed GUID values in an implementation change, with a matching owner-read test. [Registration](../src/Registration.Api/Program.cs#L99), [Attendance](../src/Attendance.Api/Program.cs#L115) |

## Authorization tests at the audited revision

The policy-to-test map uses real API endpoints and local signing keys. A 403 for a missing claim on an empty payload or nonexistent resource is supporting evidence. The wrong-role acceptance check uses a valid token with a disallowed role and an operation that would otherwise succeed. A successful write with the authorized role after a rejected request also demonstrates that the denied request did not create a duplicate.

| Protected write policy | Existing coverage | M4-06.2 or M4-06.3 result |
|---|---|---|
| `ClubsAdmin` | [`Create_NonStaff_Returns403WithoutRepositoryWrite`](../tests/Clubs.IntegrationTests/ClubEndpointTests.cs#L45) and [`Management_NonStaffWrites_Return403BeforeStorage`](../tests/Clubs.IntegrationTests/ClubManagementEndpointTests.cs#L71) use member tokens for staff-only operations and check that storage is unaffected | Covered |
| `EventsWrite` | [`Create_InsufficientIdentity_DoesNotCallDependencies`](../tests/Events.IntegrationTests/EventEndpointTests.cs#L52) denies a valid student before dependency or storage access. [`Actions_MissingOrInsufficientRole_DeniesBeforeWriting`](../tests/Events.IntegrationTests/EventLifecycleTests.cs#L41) denies publish and cancel and checks the write count | Covered |
| `registration.manage` | [`SetupRequiresManagerAndPublishedEventAndRejectsDuplicate`](../tests/Registration.IntegrationTests/BusinessEndpointTests.cs#L16) denies a student and then creates those settings as organizer | Covered |
| `registration.write` | [`SignupOwnershipCancellationAndCapacityAreEnforcedOverHttp`](../tests/Registration.IntegrationTests/BusinessEndpointTests.cs#L49) covers allowed member registration, subject binding and cross-user cancellation. Registration's access-policy tests cover service claims but do not establish wrong-role denial on the write route | Gap. Use a valid nonmember token for an otherwise valid registration and assert that the registration count and available capacity stay unchanged |
| `attendance.manage` | [`SessionRequiresManagerAndPublishedEventAndClosesIdempotently`](../tests/Attendance.IntegrationTests/BusinessEndpointTests.cs#L16) denies a student and then creates the same session as organizer | Covered |
| `attendance.write` | [`CheckInRequiresActiveMatchingRegistrationAndEnforcesOwnership`](../tests/Attendance.IntegrationTests/BusinessEndpointTests.cs#L58) denies a student and later records the same eligible check-in as staff | Covered |
| `OrganizerWrite` (Venues) | [`VenueAuthTests`](../tests/Venues.UnitTests/Api/VenueEndpointTests.cs#L124) reject tokens missing the role claim for creation/cancellation. Their requests use an empty body or a nonexistent booking | Gap. Send a valid student token for an otherwise valid booking write and assert stored state is unchanged |
| `StudentSubmit` (Feedback) | [`FeedbackAuthTests`](../tests/Feedback.UnitTests/Api/FeedbackEndpointTests.cs#L106) reject a missing-role token and empty body. The [offline submit contract tests](../tests/Feedback.ContractTests/FeedbackSubmitWithAttendanceTests.cs#L81) cover a valid submission and additional Attendance authorization | Gap. Use a valid nonmember token with a valid GUID subject and an otherwise valid submission. Assert that the request does not verify attendance or store feedback |
| `ProfileOwner` | [`ProtectedRoute_ValidTokenForAnotherUsersId_Returns403`](../tests/Profile.IntegrationTests/ProfileAuthTests.cs#L104) covers the three protected routes. [`AnotherUser_CannotReadOrReplacePicture_AndPictureIsUnchanged`](../tests/Profile.IntegrationTests/ProfileAuthTests.cs#L132) seeds the owner picture, denies another user's read and valid replacement, and verifies unchanged metadata and original bytes. The [two-device suite](../tests/Profile.E2ETests/CrossDeviceJourneyTests.cs#L57) repeats the cross-user check | Ownership covered. The policy does not use roles |

Existing tests also cover [Events draft visibility and edits](../tests/Events.IntegrationTests/EventEndpointTests.cs#L105), [lifecycle ownership](../tests/Events.IntegrationTests/EventLifecycleTests.cs#L49), [Registration record ownership](../tests/Registration.IntegrationTests/BusinessEndpointTests.cs#L49), [Attendance record ownership](../tests/Attendance.IntegrationTests/BusinessEndpointTests.cs#L58), and the [anonymous Feedback summary](../tests/Feedback.UnitTests/Api/FeedbackEndpointTests.cs#L45). The audited revision contains [captured baseline validation](evidence/milestone-4/README.md) from `83792fd`. The hosted schema verification and Dylan's reported browser behavior are documented in the [hosted checkpoint](milestone-4-hosted-profile-verification.md) and [human demo record](milestone-4-human-demo-record.md).
