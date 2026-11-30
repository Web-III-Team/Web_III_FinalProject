# M4-03 — Profile client checkpoint

Date: November 22, 2026. Owner: Dylan. Issue: #35; tasks #53, #54, #55.
Branch: `codex/m4-dylan-security`, based on Milestone 4 contracts `dd588ef`.

## Implemented

A Profile tab in `src/ClubEvents.Client` reuses the existing configured
Supabase/OIDC authorization-code PKCE sign-in and local sign-out controls.
Profile access does not require a student/organizer/staff role; the service
must independently enforce ProfileOwner using the validated token subject.

The adapter calls the agreed GET profile, PUT picture and GET picture routes.
Uploads use multipart field `file`; downloads use a bearer-authenticated fetch
and an ephemeral blob URL. The UI never places a bearer token in an image URL,
profile payload or persistent picture cache. Requests omit cookies, disallow
redirects, bypass browser caches and time out after 15 seconds. It builds image
requests from the known API route and rejects unexpected response image URLs
rather than following an arbitrary URL supplied by a response.

The client accepts JPEG/PNG up to 2,097,152 bytes inclusive, rejects empty/oversize
files early, and leaves actual image-content validation to Profile.Api. Errors
are mapped to safe messages. Failed uploads preserve the currently displayed
picture; they never claim success. Refresh reloads the account's current picture.

Private component state is remounted on subject/token changes; pending requests
are aborted and blob URLs revoked on unmount/sign-out. Late responses cannot
restore private images. Existing sign-out removes the OIDC application session
from sessionStorage and uses Supabase local sign-out. This does not establish
immediate server revocation of an already-issued access token.

## Run when the Profile API is available

1. Keep the existing public sign-in configuration in the client's ignored
   `.env.local` (Supabase URL, publishable key and public OAuth client ID).
2. Add `VITE_PROFILE_API_URL=http://localhost:5107` for local development. Use an
   HTTPS API URL for production builds. Never add a service-role key to Vite.
3. Jaden's Profile API must allow the exact client origin `http://localhost:5175`
   in its configured CORS allowlist and validate the same issuer/audience.
4. In `src/ClubEvents.Client`, run `npm ci`, then `npm run dev`. Sign in and open
   Profile. With no profile, the service's 404 presents an empty account picture.
5. Upload a JPEG/PNG, refresh, and sign out. Confirm the picture disappears.
   Independently sign into a second browser for the later M4-04 real journey.

## Verification and review

- TypeScript/Vite production build: passed. Existing >500 kB bundle warning remains.
- Client tests: 35 passed, 0 failed, 0 skipped (5 Node OAuth tests, 30 Vitest tests).
- Added 23 tests beyond the prior 12 client cases: authenticated download,
  multipart upload, format/size boundaries, safe 400/403/413/503 messages,
  unexpected destinations, account switches, pending-response cancellation,
  blob revocation and actual OIDC storage removal on successful/failed provider
  sign-out. Provider transport and Profile API are test doubles.
- Reviewed diff and whitespace. No dependency versions changed. Expanded the
  Vitest include pattern so new tests actually run alongside existing forms.
- Fixed during review: malformed profile JSON now gets a safe generic response
  error rather than displaying raw parse text.
- Backend source unchanged in this checkpoint; previous checkpoint's 466 passed /
  16 skipped remains historical evidence, not a new backend test run.
- Unexecuted: live Profile API/CORS, live provider login, real object storage,
  browser visual QA and two-device persistent-storage journey. Profile.Api is
  not present on this checkpoint's base. M4-04 remains a separate checkpoint.
- Jaden's independent peer review is pending. No PR approval or merge is claimed.

No secrets or private image data were added to source. Tests use fictional IDs,
local in-memory storage and test-only tokens; no public test-login mode was added.
