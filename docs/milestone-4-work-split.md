# Milestone 4 — Work Split (Security)

**Team:** Dylan · Felipe · Jaden
**Integration branch:** `Milestone3` · **Milestone branch:** `feature/milestone-4-security`
**PR host:** GitHub (approved in place of Azure DevOps)

Effort is in points: **S = 1–2**, **M = 3–5**, **L = 8**. Each person carries about 11–12 points.
Each person also owns one implementation area and one verification area, and reviews one other person's PR.

| Person | Implementation | Verification / documentation | Reviews | Points |
|---|---|---|---|---|
| **Jaden** | M4-02 Profile API (domain, data, storage, endpoints) | M4-01 contracts & decisions, Profile unit + integration tests, Feedback → Attendance contract test | Dylan's PRs | ~12 |
| **Dylan** | M4-03 Profile client page | M4-04 cross-device E2E test, M4-05 threat model + secrets doc | Felipe's PRs | ~12 |
| **Felipe** | M4-07 contract tests | M4-06 security audit + authorization tests, M4-08 board + milestone PR | Jaden's PRs | ~12 |

Everyone also does **M4-09**: authentication tests for the services they own.

**How to read this file:** each work item `M4-xx` becomes one GitHub issue on the board, and each task `M4-xx.y` becomes a sub-issue (or a checklist item) under it. Every task names the service and layer it touches.

---

## Day 1 — agree before splitting up (M4-01, all three sign off)

Nothing else starts until M4-01 is merged, because the client, E2E test, authorization tests, and threat model all depend on it.

**M4-01 · Contracts & security decisions** — Owner: **Jaden** · S (2) · Docs only
File: `docs/milestone-4-contracts.md`
- Profile API routes, request/response shapes, and error codes (draft below).
- Authorization matrix: every endpoint in all seven services → required policy/claim.
- Storage interface (`IProfileImageStore`) and image rules (formats, size limit).
- Secret handling: which values are secrets, where each lives (user-secrets locally, environment variables when deployed), and which keys may reach the browser.

Tasks
- M4-01.1 Profile API contract: routes, DTOs, error codes, image rules — Profile (docs)
- M4-01.2 Authorization matrix for every endpoint in all seven services — all services (docs)
- M4-01.3 Service-to-service call list with request/response shapes, for M4-07 — all services (docs)
- M4-01.4 Secrets inventory: every secret, its store per environment, browser-safe keys — all services (docs)

Acceptance criteria
- [ ] Dylan and Felipe approve the PR.
- [ ] Every existing endpoint appears in the authorization matrix with its policy.
- [ ] The Profile contract covers every success and error status the tests will assert.

### Proposed Profile API contract (confirm in M4-01)

Service: `Profile.Api` on `http://localhost:5107` / `https://localhost:7107`. All routes require a valid Supabase access token.

| Method & route | Policy | Success | Errors |
|---|---|---|---|
| `GET /profiles/{userId}` | `ProfileOwner` | 200 `{ userId, hasPicture, pictureUrl, updatedAt }` | 401, 403 (not your ID), 404 (no profile yet) |
| `PUT /profiles/{userId}/picture` (multipart, field `file`) | `ProfileOwner` | 200 profile body | 400 `invalid_image` / `unsupported_format`, 401, 403, 413 `file_too_large`, 503 `storage_unavailable` |
| `GET /profiles/{userId}/picture` | `ProfileOwner` | 200 image bytes, `Cache-Control: private, no-store` | 401, 403, 404, 503 |

- `ProfileOwner` = authenticated **and** the token's `sub` equals `{userId}`. The ID in the route is never trusted on its own.
- `pictureUrl` is the API route above, never a Supabase Storage URL and never containing a token. The API streams the image, so there are no temporary links to expire.
- Allowed: JPEG and PNG, **max 2 MB**. The declared content type, the file's magic bytes, and a successful header parse must all agree.
- Storage: private Supabase bucket `profile-pictures`, object key `{userId}/{guid}.{ext}`. Service-role key server-side only.
- Persistence: `profile.profiles (user_id PK, picture_object_key, content_type, size_bytes, updated_at)`.
- Update order: upload the new object → save the profile row → delete the old object. If the upload or the save fails, the saved profile is unchanged.

---

## Jaden — Profile service backend (~12 pts)

**M4-02 · Profile service** — L (8) · `Profile.Domain`, `Profile.Data`, `Profile.Api`
Depends on: M4-01
- Domain: `Profile` entity, `ProfileImageValidator` (format, size, magic bytes, header parse), domain exceptions.
- Data: `profile` schema + EF repository + in-memory repository; `IProfileImageStore` with a Supabase Storage implementation and an in-memory fake.
- API: the three endpoints, `ProfileOwner` policy, auth setup matching the other services, 503 on storage failure without leaking keys, bucket names, or stack traces.
- `database/profile/schema.sql` + setup README (bucket creation, secrets).
- Add all new projects to `ClubEvents.slnx`.

Tasks
- M4-02.1 `Profile` entity, `ProfileImageValidator`, domain exceptions — Profile.Domain
- M4-02.2 Validator unit tests — `tests/Profile.UnitTests`
- M4-02.3 Profile repository (EF + in-memory) and `database/profile/schema.sql` — Profile.Data
- M4-02.4 `IProfileImageStore`: Supabase Storage implementation + in-memory fake — Profile.Data
- M4-02.5 Endpoints, `ProfileOwner` policy, auth, CORS, config — Profile.Api
- M4-02.6 API + persistence integration tests — `tests/Profile.IntegrationTests`
- M4-02.7 `ClubEvents.slnx` entries, setup README (bucket, secrets, run steps) — repo / docs

Acceptance criteria
- [ ] Unit tests (`tests/Profile.UnitTests`): valid JPEG/PNG accepted; wrong format, misleading content type, malformed file, empty file, and a file one byte over 2 MB rejected; exactly 2 MB accepted.
- [ ] Integration tests (`tests/Profile.IntegrationTests`): correct status codes and response bodies for every route; a rejected upload leaves the saved profile and stored image unchanged; a storage failure returns 503 with no secret details, and the profile is unchanged.
- [ ] If the database save fails after the image upload, the API returns 503, the saved profile is unchanged, and the new object is deleted (best effort, logged without secrets).
- [ ] No secrets in source; `dotnet build` and `dotnet test` pass.

---

## Dylan — Client, cross-device journey, threat model (~12 pts)

**M4-03 · Profile client page** — M (3) · `Profile.Client` (or a tab in `ClubEvents.Client`)
Depends on: M4-01 (can start against the in-memory API mode before M4-02 merges)
- Sign in with Supabase, upload a picture, show the current picture (fetched with the bearer token, shown as a blob URL), sign out.
- Only the publishable/anon key in the browser.

Tasks
- M4-03.1 Scaffold the page with Supabase sign-in and sign-out — Profile.Client
- M4-03.2 Upload form and current-picture view (bearer fetch → blob URL) — Profile.Client
- M4-03.3 Show API errors (format, size, 403, 503) clearly — Profile.Client

Acceptance criteria
- [ ] Upload shows the new picture; a rejected file shows the API's error message.
- [ ] After sign-out, the page can no longer load the picture, and the session is gone from local storage.

**M4-04 · Cross-device E2E test** — M (3) · `tests/Profile.E2ETests`
Depends on: M4-02
- API-level journey with two independent clients ("Device A" and "Device B"), each with its own separately issued token for the same user. Device B never reuses Device A's token.
- Plus written manual steps for the real browser demo (two browsers or one normal + one private window).

Tasks
- M4-04.1 Test project and two-device fixture (separate clients, separately issued tokens) — `tests/Profile.E2ETests`
- M4-04.2 Journey tests: upload, second upload, other user blocked, sign-out — `tests/Profile.E2ETests`
- M4-04.3 Real demo with live Supabase sign-in on two browsers: written steps + screenshots — docs

Acceptance criteria
- [ ] Device A uploads → Device B independently signs in → `GET` returns 200 with the same bytes and `updatedAt`.
- [ ] Device A uploads a second picture → Device B sees the new one.
- [ ] A second user cannot read or replace the picture (403), and the picture is unchanged afterwards.
- [ ] After Device A signs out, Device A's client has no token; Device B still works.

**M4-05 · Threat model + configuration & secrets** — M (5) · `docs/threat-model.md`
Depends on: M4-01
- Threats and mitigations for authentication, authorization, profile data, image upload & storage, and device/session lifecycle.
- Include: what sign-out does and doesn't revoke (access tokens stay valid until they expire; local vs. global sign-out), token lifetime, why images are proxied instead of public URLs, service-role key handling.
- Configuration & secrets section: every secret, where it's stored per environment, and how to rotate it.

Tasks
- M4-05.1 Threats + mitigations: authentication, authorization, profile data — docs
- M4-05.2 Threats + mitigations: image upload & storage, device/session lifecycle — docs
- M4-05.3 Configuration & secrets section — docs
- M4-05.4 Link every threat to its test or manual check — docs

Acceptance criteria
- [ ] Every threat links to a mitigation and to the test or manual check that verifies it.
- [ ] Jaden and Felipe review it for accuracy.

---

## Felipe — Audit, authorization tests, contract tests, board (~12 pts)

**M4-06 · Security audit + authorization tests** — M (4) · all services
Depends on: M4-01 (Profile part also depends on M4-02)
- Audit every endpoint in all seven services against the authorization matrix; record findings as Fixed or Deferred.
- Authorization tests: signed-in user with the wrong role is denied (403) on organizer-only routes; a user cannot read or replace another user's profile by changing the ID (403, and the data is unchanged).

Tasks
- M4-06.1 Audit Clubs, Events, Registration, Attendance, Venues, Feedback endpoints against the matrix — all Api projects
- M4-06.2 Wrong-role 403 tests for each protected write policy — each service's test project
- M4-06.3 Cross-user Profile tests (read and replace another user's picture) — `tests/Profile.IntegrationTests`
- M4-06.4 Write `docs/security-audit.md` with Fixed / Deferred findings — docs

Acceptance criteria
- [ ] Audit report in `docs/security-audit.md` covering every endpoint.
- [ ] At least one wrong-role test per protected write policy, and the cross-user Profile tests.

**M4-07 · Contract tests** — M (5) · consumer/provider pairs
Depends on: M4-01
- The code makes five service-to-service calls. Felipe covers four; Jaden covers Feedback → Attendance (his consumer).
- For each call: the request/response shape matches, and the consumer handles the dependency being down, timing out, or returning invalid data (expected 503 or error code, no secret details leaked).

Tasks
- M4-07.1 Events → Clubs (`IClubEligibilityClient`) — Events.Api / Clubs.Api
- M4-07.2 Registration → Events (`EventPlanning` client) — Registration.Api / Events.Api
- M4-07.3 Attendance → Events (`EventPlanning` client) — Attendance.Api / Events.Api
- M4-07.4 Attendance → Registration (`Registration` client) — Attendance.Api / Registration.Api
- M4-07.5 Feedback → Attendance (`AttendanceApi` client) — **Jaden** — Feedback.Api / Attendance.Api

Acceptance criteria
- [ ] Each pair has a success test and at least two failure tests.
- [ ] Tests run offline (test doubles, no live services).

**M4-08 · Work board + milestone PR** — S (2)
- GitHub Projects board: every item here with owner, linked tasks, dependencies, acceptance criteria, and status.
- Final PR `feature/milestone-4-security` → `Milestone3` with change summary, test results, threat model link, cross-device evidence, and manual verification notes.

Tasks
- M4-08.1 Create the board, issues, sub-issues, assignees, dependencies, and status columns — GitHub
- M4-08.2 Collect evidence: board screenshots, `dotnet test` output, threat model, cross-device demo, manual notes — docs
- M4-08.3 Open the milestone PR with summary, security validation results, and review notes — GitHub

Acceptance criteria
- [ ] Every commit and PR links to its board item.
- [ ] Every item is in Done with its review and verification results linked.
- [ ] The milestone PR includes board screenshots and the full `dotnet test` output.

---

## Everyone

**M4-09 · Authentication tests for your own services** — S (1 each)
- Jaden: Venues, Feedback, Profile · Dylan: Registration, Attendance · Felipe: Clubs, Events
- Per protected endpoint group: missing token, malformed token, expired token, wrong issuer, wrong audience, and untrusted signing key → 401; valid token → accepted.
- Tasks: M4-09.1 Venues, M4-09.2 Feedback, M4-09.3 Profile (Jaden) · M4-09.4 Registration, M4-09.5 Attendance (Dylan) · M4-09.6 Clubs, M4-09.7 Events (Felipe) — each in that service's test project.

**Rules for every PR**
- Branch from `feature/milestone-4-security` (e.g. `jaden/profile-service`) and PR back into it.
- Follow R-PIV: research → plan on the issue → implement in small slices → validate with `dotnet build` + `dotnet test`.
- Validate your own changes, and include the test results in the PR.
- If something can't reasonably be automated (e.g. real Supabase sign-in, the real Storage bucket), write reproducible manual steps and the result in your PR. M4-08 collects them.
- A different team member reviews and approves before merge (rotation above). Findings are recorded as Fixed or Deferred.
- Commits are authored by you. AI-assisted work is fine, but you must review and validate it yourself.

## Dependency order

```
M4-01 contracts ─┬─► M4-02 Profile API ─┬─► M4-04 E2E
                 │                      └─► M4-06 (Profile authz tests)
                 ├─► M4-03 client (in-memory mode first)
                 ├─► M4-05 threat model
                 ├─► M4-06 audit (existing services)
                 └─► M4-07 contract tests
M4-09 any time · M4-08 board on day 1, milestone PR last
```
