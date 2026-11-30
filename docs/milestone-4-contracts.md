# Milestone 4 — Contracts & Security Decisions

Work item **M4-01** (#33). Owner: Jaden. Reviewers: Dylan and Felipe (both must approve).
Sections map to sub-issues: §1 → #42, §2 → #43, §3 → #44, §4 → #45.

This document is the agreed interface for parallel Milestone 4 work. Sections 2–4 record the code as it is on
`feature/milestone-4-security` at the time of writing; findings are listed with an owner and the issue that
fixes them. Nothing in this PR changes code.

---

## 1. Profile API contract (#42)

**Service:** `Profile.Api` (new), layers `Profile.Domain` → `Profile.Data` → `Profile.Api`.
**Local URLs:** `http://localhost:5107`, `https://localhost:7107`.
**Auth:** Supabase JWT bearer, same validation as the other services (issuer, audience, signature, lifetime,
`MapInboundClaims = false`, `NameClaimType = "sub"`, `RoleClaimType = "user_role"`). Unconfigured
`Auth:Authority` fails every protected request.

### 1.1 Policy

| Policy | Rule |
|---|---|
| `ProfileOwner` | Authenticated, exactly one `sub` claim that is a non-empty GUID, **and** `sub` equals the route `{userId}` |

- Any signed-in user can manage their own profile. No `user_role` is required, so a new account without a role
  can still set a picture.
- The route ID is only compared against the token. It is never trusted on its own, and no other source of
  identity (body, query, header) is read.
- A mismatch returns **403** (not 404). User IDs are random UUIDs, so this reveals nothing useful.

### 1.2 Routes

| Method & route | Policy | Request | Success | Errors |
|---|---|---|---|---|
| `GET /profiles/{userId}` | `ProfileOwner` | — | 200 `ProfileResponse` | 401, 403, 404 `profile_not_found`, 503 `storage_unavailable` |
| `PUT /profiles/{userId}/picture` | `ProfileOwner` | `multipart/form-data`, one part named `file` | 200 `ProfileResponse` | 400 `missing_file` / `unsupported_format` / `invalid_image`, 401, 403, 413 `file_too_large`, 503 `storage_unavailable` |
| `GET /profiles/{userId}/picture` | `ProfileOwner` | — | 200 image bytes | 401, 403, 404 `picture_not_found`, 503 `storage_unavailable` |
| `GET /health` | public | — | 200 `{ service, status }` | — |

`PUT` creates the profile on first upload, so there is no separate create route. `{userId}` has a `guid` route
constraint, so a malformed ID doesn't match any route and returns a plain 404. A database failure and a
Storage failure return the same 503 body, so callers can't tell which dependency failed.

### 1.3 Response shapes

```jsonc
// ProfileResponse
{
  "userId": "8d1b…",                                  // GUID, equals token sub
  "hasPicture": true,
  "pictureUrl": "/profiles/8d1b…/picture",          // API route, or null when hasPicture is false
  "pictureContentType": "image/png",                 // or null
  "updatedAt": "2026-11-22T18:04:11Z"                // UTC
}

// ApiErrorResponse (same shape as the other services)
{ "status": 413, "title": "Image is larger than 2 MB.", "code": "file_too_large" }
```

- `GET …/picture` returns the raw bytes with `Content-Type` set to the stored type and
  `Cache-Control: private, no-store`, plus `X-Content-Type-Options: nosniff`.
- Error bodies never include storage URLs, bucket names, object keys, keys, stack traces, or upstream error text.

### 1.4 Image rules

| Rule | Value |
|---|---|
| Formats | JPEG (`image/jpeg`) and PNG (`image/png`) only |
| Size | 1 byte to **2 MB** (2,097,152 bytes) inclusive. Over → 413. Empty → 400 `invalid_image` |
| Declared type | The multipart part's `Content-Type` must be one of the two above, else 400 `unsupported_format` |
| Magic bytes | JPEG starts `FF D8 FF`; PNG starts `89 50 4E 47 0D 0A 1A 0A`. Must match the declared type, else 400 `invalid_image` (catches a misleading content type) |
| Header parse | PNG: valid `IHDR` chunk with non-zero width and height. JPEG: a valid SOF marker with non-zero width and height before end of data. Otherwise 400 `invalid_image` |
| File name | Ignored. The extension is never used to decide the type |

Validation lives in `Profile.Domain` (`ProfileImageValidator`) and throws domain exceptions that the API maps
to the codes above. A rejected upload never touches storage or the database.

### 1.5 Storage and persistence

- **Bucket:** private Supabase Storage bucket `profile-pictures` (public access off).
- **Object key:** `{userId}/{newGuid}.{jpg|png}`. A new key per upload, so an old URL can never show a new
  image by accident and a half-finished upload can't overwrite the current one.
- **Access:** only `Profile.Api`, using the service-role key from server configuration. The browser never talks
  to Storage.
- **Table:** schema `profile`, table `profiles`:

| Column | Type | Notes |
|---|---|---|
| `user_id` | `uuid` PK | Supabase `auth.users.id`, no cross-schema FK |
| `picture_object_key` | `text` null | Current object key |
| `content_type` | `varchar(32)` null | `image/jpeg` or `image/png` |
| `size_bytes` | `integer` null | 1 to 2,097,152 |
| `updated_at` | `timestamptz` | UTC |

### 1.6 Update order and failure handling

1. Validate the file (no side effects on failure).
2. Upload the new object. Failure → 503 `storage_unavailable`; profile unchanged.
3. Save the profile row with the new key. Failure → delete the new object (best effort, logged without
   secrets), return 503; profile unchanged.
4. Delete the previous object (best effort). Failure is logged; the profile already points at the new image.

### 1.7 Interfaces (`Profile.Data`)

```csharp
public interface IProfileRepository
{
    Task<UserProfile?> GetAsync(Guid userId, CancellationToken ct);
    Task SaveAsync(UserProfile profile, CancellationToken ct);       // insert or update
}

public interface IProfileImageStore
{
    Task UploadAsync(string objectKey, ReadOnlyMemory<byte> content, string contentType, CancellationToken ct);
    Task<byte[]?> ReadAsync(string objectKey, CancellationToken ct); // null when missing
    Task DeleteAsync(string objectKey, CancellationToken ct);        // missing object is not an error
}
// Implementations: EfProfileRepository, InMemoryProfileRepository,
//                  SupabaseProfileImageStore, InMemoryProfileImageStore (dev/test fake, can be told to fail)
// Failures surface as ProfileRepositoryUnavailableException / ProfileStorageUnavailableException.
```

The domain entity is `UserProfile` (a class named `Profile` would clash with the `Profile.*` namespaces).
Images are at most 2 MB, so the store works with byte arrays rather than streams.

### 1.8 Client usage (for M4-03 and M4-04)

- Fetch the picture with `Authorization: Bearer <token>`, then show it with `URL.createObjectURL(blob)`.
  A plain `<img src="/profiles/…/picture">` won't work because it can't send the token. This is intended.
- The client gets `userId` from the Supabase session's user ID. The API still checks it against the token.
- Sign-out: `supabase.auth.signOut()` clears the local session; then revoke any blob URLs.

---

## 2. Authorization matrix (#43)

Roles come from the `user_role` claim. The Supabase access-token hook
(`database/registration-attendance/auth-hook.sql`) copies it from the server-controlled `app_metadata`, never
from user-editable metadata. Valid values: `student`, `organizer`, `staff`.
"Member" below means any of the three.

### 2.1 Policies by service

| Service | Policy | Requires |
|---|---|---|
| Venues | `AuthenticatedRead` | Member (role check added for F4) |
| Venues | `OrganizerWrite` | `organizer` or `staff` |
| Feedback | `AuthenticatedRead` | Member |
| Feedback | `StudentSubmit` | Member |
| Clubs | `ClubsRead` | Member + `sub` present |
| Clubs | `ClubsAdmin` | `staff` + `sub` present |
| Events | `EventsRead` | Member + `sub` present |
| Events | `EventsWrite` | `organizer` or `staff` + `sub` present |
| Registration | `registration.access`, `.read`, `.write` | Member + exactly one GUID `sub` |
| Registration | `registration.manage` | `organizer` or `staff` + GUID `sub` |
| Attendance | `attendance.access`, `.read` | Member + exactly one GUID `sub` |
| Attendance | `attendance.write`, `.manage` | `organizer` or `staff` + GUID `sub` |
| Profile | `ProfileOwner` | Authenticated + GUID `sub` equal to route `{userId}` |

Registration, Attendance, Venues, Feedback, and Profile set a **fallback policy**, so a new endpoint without a
policy is still protected. Clubs and Events don't yet (see F5).

### 2.2 Every endpoint

| Service | Method & route | Policy | Extra check in handler |
|---|---|---|---|
| Venues | `GET /rooms` | `AuthenticatedRead` | — |
| Venues | `POST /venue-bookings` | `OrganizerWrite` | — |
| Venues | `GET /venue-bookings/{id}` | `AuthenticatedRead` | — |
| Venues | `POST /venue-bookings/{id}/cancel` | `OrganizerWrite` | — |
| Feedback | `POST /feedback` | `StudentSubmit` | Attendance record must exist, match the event, and belong to the token `sub` (forwarded-token lookup, C5) |
| Feedback | `GET /feedback/{id}` | `AuthenticatedRead` | None (see F6) |
| Feedback | `GET /events/{eventId}/feedback-summary` | **Public** (`AllowAnonymous`, intentional) | — |
| Clubs | `GET /health` | Public | — |
| Clubs | `GET /access` | `ClubsRead` | — |
| Clubs | `POST /access` | `ClubsAdmin` | — |
| Clubs | `POST /clubs` | `ClubsAdmin` | — |
| Clubs | `GET /clubs/{id}` | `ClubsRead` | — |
| Clubs | `POST /clubs/{id}/organizers` | `ClubsAdmin` | — |
| Clubs | `PATCH /clubs/{id}/status` | `ClubsAdmin` | — |
| Clubs | `GET /clubs/{id}/organizers/{organizerId}/eligibility` | `ClubsRead` | — |
| Events | `GET /health` | Public | — |
| Events | `GET /access` | `EventsRead` | — |
| Events | `POST /access` | `EventsWrite` | — |
| Events | `POST /events` | `EventsWrite` | Actor `sub` must equal `organizerId`; club eligibility call |
| Events | `GET /events/{id}` | `EventsRead` | Unpublished events visible only to their organizer or staff |
| Events | `PUT /events/{id}` | `EventsWrite` | Owning organizer only (staff can't edit) |
| Events | `POST /events/{id}/publish` | `EventsWrite` | Owning organizer only |
| Events | `POST /events/{id}/cancel` | `EventsWrite` | Owning organizer only |
| Registration | `GET /health` | Public | — |
| Registration | `GET /access` | `registration.access` | — |
| Registration | `POST /registration-events` | `registration.manage` | Event lookup (see F1) |
| Registration | `GET /registration-events/{eventId}` | `registration.read` | — |
| Registration | `POST /registrations` | `registration.write` | Student ID taken from token `sub` |
| Registration | `GET /registrations/{id}` | `registration.read` | Own record, or organizer/staff |
| Registration | `POST /registrations/{id}/cancel` | `registration.write` | Only the caller's own registration (repository matches ID and token `sub`) |
| Attendance | `GET /health` | Public | — |
| Attendance | `GET /access` | `attendance.access` | — |
| Attendance | `POST /check-in-sessions` | `attendance.manage` | Event lookup (see F2) |
| Attendance | `GET /check-in-sessions/{eventId}` | `attendance.read` | — |
| Attendance | `POST /check-in-sessions/{eventId}/close` | `attendance.manage` | — |
| Attendance | `POST /check-in-sessions/{eventId}/check-ins` | `attendance.write` | Registration lookup with forwarded token |
| Attendance | `GET /attendance/{id}` | `attendance.read` | Own record, or organizer/staff |
| Profile | `GET /profiles/{userId}` | `ProfileOwner` | — |
| Profile | `PUT /profiles/{userId}/picture` | `ProfileOwner` | — |
| Profile | `GET /profiles/{userId}/picture` | `ProfileOwner` | — |
| Profile | `GET /health` | Public | — |

The "Extra check" column comes from the handlers and application services (`EventService`,
`EventLifecycleService`, the Registration repositories). M4-06 confirms each one with a test.

---

## 3. Service-to-service calls (#44)

### 3.1 Standard (decision)

A service that calls another service **forwards the caller's bearer token** (`Authorization: Bearer …`) and
lets the provider apply its normal policy. No service-to-service secret or service account is added this
milestone.

Consumer rules:
- Base URLs come from configuration. HTTPS is required, except `http://localhost` in Development/Testing.
- Missing configuration, timeout, connection failure, 5xx, or an unparseable/mismatched body → **503**
  `dependency_unavailable`. Never fall back to "allowed".
- Provider 404 → the consumer's own not-found/validation error (400 or 404).
- Provider 401/403 → the consumer returns 403 (the caller lacks access), not 503.
- Error responses never include the provider's URL, response body, or exception text.
- Timeout: a short explicit timeout on every client. Registration, Attendance, and Feedback use 5 s; Events
  uses 10 s.

### 3.2 Calls

| # | Consumer → Provider | Request | Fields the consumer reads | Forwards token? | Fails closed? | Status |
|---|---|---|---|---|---|---|
| C1 | Events → Clubs | `GET clubs/{clubId}/organizers/{organizerId}/eligibility` (config `Services:Clubs:BaseUrl`) | `clubId`, `organizerId`, `isActive`, `isOrganizer` (all required, IDs must match) | Yes | Yes | ✅ Meets standard |
| C2 | Registration → Events | `GET /events/{eventId}` (config `EventPlanning:BaseUrl`) | `id`, `status` | **No** | Yes | ❌ F1 |
| C3 | Attendance → Events | `GET /events/{eventId}` (config `EventPlanning:BaseUrl`) | `id`, `status` | **No** | Yes | ❌ F2 |
| C4 | Attendance → Registration | `GET /registrations/{registrationId}` (config `Registration:BaseUrl`) | `id`, `eventId`, `studentId`, `status` | Yes | Yes | ✅ Meets standard |
| C5 | Feedback → Attendance | `GET /attendance/{attendanceId}` (config `Services:Attendance:BaseUrl`) | `id`, `eventId`, `studentId` (all required; must match the request and token `sub`) | Yes | Yes | ✅ Fixed (F3) |

Provider response types: C1 `ClubEligibilityResponse(ClubId, OrganizerId, IsActive, IsOrganizer)`;
C2/C3 `EventResponse(Id, ClubId, OrganizerId, Title, Description, StartsAt, EndsAt, Status, Version)`;
C4 `EventRegistrationResponse(Id, EventId, StudentId, Status, …)`;
C5 `AttendanceResponse(Id, EventId, RegistrationId, StudentId, CheckedInAt)`.

### 3.3 What M4-07 tests for each call

For every row: the consumer's expected fields exist in the provider's response with compatible types, and the
consumer returns the documented error when the provider is down, times out, returns 401/403/404/500, or
returns a body with missing or mismatched fields. C1–C4: Felipe (#67–#70). C5: Jaden (#71).

---

## 4. Secrets and configuration inventory (#45)

### 4.1 Where values live

| Environment | Store |
|---|---|
| Local development | `dotnet user-secrets` for secrets; `appsettings.Development.json` for non-secret settings |
| Tests | Test doubles and in-memory settings only. No real secrets |
| Deployed | Environment variables (`Section__Key`) set in the host's secret settings |
| Source control | Empty placeholders only |
| Browser | Public values only (Supabase URL, publishable/anon key, public OAuth client ID) |

### 4.2 Server values

| Key | Services | Secret? | Notes |
|---|---|---|---|
| `Auth:Authority` | All | No | `https://<ref>.supabase.co/auth/v1` |
| `Auth:Audience` | All | No | `authenticated` |
| `ConnectionStrings:VenuesDb` | Venues | **Yes** | |
| `ConnectionStrings:FeedbackDb` | Feedback | **Yes** | |
| `ConnectionStrings:ClubsDb` | Clubs | **Yes** | |
| `ConnectionStrings:EventsDb` | Events | **Yes** | |
| `ConnectionStrings:Registration` | Registration | **Yes** | |
| `ConnectionStrings:Attendance` | Attendance | **Yes** | |
| `ConnectionStrings:ProfileDb` | Profile | **Yes** | New |
| `Supabase:ServiceRoleKey` | Profile | **Yes — highest impact** | Bypasses all Supabase row-level security. Server only, never logged |
| `Supabase:Url` | Profile | No | |
| `Supabase:BucketName` | Profile | No | `profile-pictures` |
| `Services:Clubs:BaseUrl` | Events | No | |
| `EventPlanning:BaseUrl` | Registration, Attendance | No | |
| `Registration:BaseUrl` | Attendance | No | |
| `Services:Attendance:BaseUrl` | Feedback | No | Replaces the old `ATTENDANCE_API_URL` env var (F3) |
| `Feedback:AllowUnverifiedAttendance` | Feedback | No | Development-only opt-in to skip the Attendance check; ignored elsewhere |
| `Client:AllowedOrigins` | Registration, Attendance | No | CORS |
| `Cors:AllowedOrigins` | Profile, Venues, Feedback | No | CORS (Venues and Feedback added for F8) |
| `*:UseInMemory` | Venues, Feedback, Registration, Attendance | No | Development only |

### 4.3 Client values

| Client | Variables | All public? |
|---|---|---|
| `ClubEvents.Client` | `VITE_SUPABASE_URL`, `VITE_SUPABASE_PUBLISHABLE_KEY`, `VITE_OAUTH_CLIENT_ID`, API URLs | Yes |
| `ClubsEvents.Client` | `VITE_SUPABASE_URL`, `VITE_SUPABASE_ANON_KEY`, API URLs; `*_API_TARGET` are dev-proxy only | Yes |
| `Venues.Client`, `Feedback.Client` | `VITE_SUPABASE_URL`, `VITE_SUPABASE_ANON_KEY`, API URL | Yes |
| `Profile` client (new) | `VITE_SUPABASE_URL`, `VITE_SUPABASE_PUBLISHABLE_KEY`, `VITE_PROFILE_API_URL` | Yes |

Real `.env.local` files are git-ignored (`.env.*` with `!.env.example`).

### 4.4 Rotation

- **Service-role key:** rotate in Supabase (Settings → API), update the Profile host's environment variable and
  each developer's user-secrets, then restart `Profile.Api`.
- **Database passwords:** rotate in Supabase, then update every connection string that uses them.
- **Signing keys:** Supabase rotates asymmetric JWT keys through JWKS; the APIs pick up new keys automatically.

---

## 5. Findings

| ID | Finding | Severity | Owner | Fixed by |
|---|---|---|---|---|
| F1 | Registration → Events doesn't forward the token. `GET /events/{id}` requires `EventsRead`, so the call gets 401 and `POST /registration-events` always returns 503 against a real Events API | High (feature broken) | Dylan | #68 |
| F2 | Attendance → Events doesn't forward the token, so `POST /check-in-sessions` always returns 503 against a real Events API | High (feature broken) | Dylan | #69 |
| F3 | Feedback → Attendance skips verification and returns "allowed" when `ATTENDANCE_API_URL` is unset, in any environment. It also sends no token, doesn't check the record's `eventId`, and doesn't tie the record to the submitting student | High (fails open) | Jaden | **Fixed** in #71: `HttpAttendanceVerifier` forwards the token, checks `eventId` and `studentId`, fails closed, 5 s timeout; skipping is a Development-only opt-in |
| F4 | Venues `AuthenticatedRead` accepts a signed-in user with no `user_role`; every other read policy requires a member role | Low | Jaden | **Fixed** (Venues `AuthenticatedRead` now requires a member role) |
| F5 | Venues, Feedback, Clubs, and Events have no fallback authorization policy, so a new endpoint without a policy would be public | Medium | Each owner | **Fixed** for Venues and Feedback (and Profile); Clubs and Events open in #63 |
| F6 | `GET /feedback/{id}` returns any feedback (rating and comment) to any member, with no ownership check | Low (no student ID is stored) | Jaden | Open, #63 (audit) |
| F7 | No API project has a `UserSecretsId`, so `dotnet user-secrets` can't be used as the documented local secret store | Medium | Each owner | **Fixed** for Venues, Feedback, Profile; others open in #78–#81 |
| F8 | Venues and Feedback have no CORS setup, so their clients can't call them cross-origin | Low (dev usability) | Jaden | **Fixed** in #75, #76 (`Cors:AllowedOrigins`) |

Each owner either fixes their finding in the linked issue or records it as Deferred with a reason in
`docs/security-audit.md` (M4-06).

---

## Sign-off

- [ ] Jaden — author
- [ ] Dylan — reviewed
- [ ] Felipe — reviewed
