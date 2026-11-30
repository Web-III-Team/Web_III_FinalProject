# M4-04 — Cross-device Profile journey

> **Current manual-test status (reported November 22):** Dylan confirms the two-browser behavior checklist passed: independent sign-ins, upload/replacement visibility, cross-user denial and isolated sign-out. The demo is **no longer skipped**. Storage mode, tested revision and screenshot artifacts were not supplied. See [human test record](milestone-4-human-demo-record.md). Earlier skipped/unexecuted statements below describe previous checkpoints only. The 16 automated database skips remain unchanged.

Owner: Dylan. Date: November 22, 2026. Issue #36; tasks #56, #57, #58.
Working branch: `codex/m4-dylan-security`.

## Dependency and automated scope

Jaden's Profile implementation exists at `origin/jaden/milestone-4` (`b5aef9d`).
It was locally merged for this checkpoint, preserving his commits; it is not yet
merged into the shared `feature/milestone-4-security` branch. This is not peer
approval of Jaden's implementation or an authorization to merge shared branches.

`tests/Profile.E2ETests` exercises the actual Profile HTTP endpoints, framework
bearer validation, application orchestration and shared in-memory repository/image
store. It reuses source-linked provider test builders, not a reference to another
test assembly. JWTs are separately minted by the test issuer (distinct jti), and
clients never copy one another's tokens. A deterministic clock proves updatedAt
changes after replacement. Both clients access the same host-owned store.

Tests cover:

- A uploads, B independently obtains its own token for the same account and reads
  the identical profile/updatedAt and bytes; A replaces and B sees the new state.
- A removes its local Authorization header and gets 401 for profile, picture and
  upload; B still reads the latest picture. This models local API-client logout,
  not browser logout, provider refresh revocation or invalidation of the old JWT.
- A different user's valid token gets 403 for profile, picture and replacement;
  original profile and image bytes remain unchanged.
- Rejected malformed replacement returns 400 invalid_image; B still sees the
  original profile and bytes. Image responses assert type, no-store/private,
  nosniff, and byte equality.

Browser session removal is separately tested by the Profile client checkpoint
using the actual OIDC storage manager with mocked provider transport.
These are deterministic API-level E2E journeys, as assigned in the work split;
they are not a live browser/identity-provider/object-storage demonstration.

## Reproduce automated checks

From the repository root:

```powershell
dotnet test tests/Profile.E2ETests/Profile.E2ETests.csproj
dotnet build ClubEvents.slnx
dotnet test ClubEvents.slnx --no-build
```

For browser-session/component coverage:

```powershell
cd src/ClubEvents.Client
npm ci
npm test
npm run build
```

## Live two-browser procedure — pending, no screenshots claimed

Use a test account and test backend storage only. Never copy access/refresh tokens,
browser session storage, OAuth callbacks or keys between windows. The same email
alone is insufficient evidence: both sign-ins must resolve to the same account.

1. Configure Jaden's Profile API following [its setup guide](../database/profile/README.md).
   For the persistence demonstration use the real owned profile table and private
   bucket, with Profile:UseInMemory=false. Configure the validated issuer/audience,
   secure DB connection and server-only Storage key outside source control.
   Use approved secret editors; keep real values out of screenshots/history.
2. The client is `src/ClubEvents.Client`, at http://localhost:5175 in development.
   In its ignored `.env.local`, configure the public identity-provider settings
   and VITE_PROFILE_API_URL=http://localhost:5107. Keep registered callbacks aligned
   with http://localhost:5175/oauth/callback; deploy with HTTPS origins separately.
3. Profile.Api currently defaults to CORS origin http://localhost:5177. In the
   PowerShell terminal used to start this API, override it for this client:

   ```powershell
   $env:Cors__AllowedOrigins__0 = 'http://localhost:5175'
   dotnet run --project src/Profile.Api --launch-profile http
   ```

   This changes only that process configuration. Local HTTP is a development
   demonstration; do not disable metadata or certificate validation. For deployment,
   configure exact HTTPS API/client origins. Start the client with npm run dev in
   its own terminal. Do not run two clients on port 5175.
4. Device A: open a normal browser window and independently sign in. Open Profile
   and upload a small valid PNG. Expect success and the rendered picture. Capture
   the picture, last-updated display and redacted 200/profile/image evidence.
5. Device B: use a different browser or private window with separate storage.
   Independently complete sign-in to the same account, open Profile, and refresh.
   Expect the same picture/updatedAt and a successful authorized image fetch.
   If comparing raw bytes, compare local SHA-256 hashes of the controlled image and
   authorized response body without exporting tokens. Do not merely compare URLs.
6. On A upload a visibly different valid JPEG/PNG. Refresh B. Expect the new picture
   and updatedAt. A server restart followed by B refresh should retain the picture
   when real persistent storage is configured; in-memory mode will not satisfy this.
7. In a third isolated browser sign in as another test user. With an approved local
   test client, request the first account's profile/picture and attempt replacement
   using this third user's own credentials. Expect 403 on each and unchanged original
   bytes/profile. Do not expose tokens in console commands, URLs or screenshots.
8. Sign out A. Confirm picture removal, missing local OIDC/authorization session,
   and no authenticated picture request after refresh. B must still refresh/read
   successfully. If provider sign-out fails, record the actual error instead of
   claiming session clearing passed. Already-issued JWT expiry limits still apply.
9. Try an empty file, unsupported format, misleading MIME, exactly 2 MB and one byte
   over. Check contract errors and unchanged stored picture after each rejection.
   Check private bucket anonymous access is denied. Follow [threat-model checks](threat-model.md)
   M01–M08 for the rest of hosted security verification.

## Evidence record (operator fills after execution)

- Operator / timestamp / commit / environment: **not executed**.
- Backend persistence mode, provider issuer/audience, configured JWT lifetime:
  **not inspected live**. Never include credentials or token values.
- A initial upload and B read (status, byte hashes, updatedAt): **pending**.
- Replacement and persistence across backend restart: **pending**.
- Other-user GET/PUT denial and unchanged data: **pending**.
- A local sign-out / B unaffected: **pending**.
- Private bucket, headers, CORS and boundary checks: **pending**.
- Redacted screenshots / network evidence: **none captured**.
- Findings and fixed/deferred dispositions: **pending live run**.

## Review and limitations

The API journey tests passed 3/3 locally. Full solution results are recorded in
the checkpoint result below once the combined run completes. Existing client
checkpoint results were 35 passed; clients were not changed or rerun here.
No real credentials were read or used. No live Supabase sign-in, database query,
Storage access or screenshots were performed. Task #58 remains open until actual
manual evidence exists. Do not mark issue #36 fully done from in-memory tests.
Jaden reviews Dylan's PR; Felipe reviews Jaden's Profile work. Both remain human
gates. Local dependency integration does not provide either signoff.

## Combined checkpoint result

- Solution build: passed, 0 warnings, 0 errors.
- Solution tests: **577 passed, 0 failed, 16 skipped**.
- Included Profile suites: 50 unit, 58 integration and 3 API-level journey tests
  passed. Other service regressions passed; database skip counts remain Feedback 4,
  Clubs 6 and Events 6. No skipped test is counted as passed.
- Reviewed the new test diff and linked-source project wiring; each new project is
  included in ClubEvents.slnx. Tests remain offline and use no real credentials.
- Documented CORS origin mismatch as a local configuration requirement, not a
  successful live browser check. Historical documents retain their dated scope.

## Actual readiness inspection — November 22

See [live-readiness evidence](milestone-4-live-readiness.md). Local HTTP/CORS checks
and signed-out browser UI passed; its screenshot is captured. Hosted metadata
showed no profile table or profile-pictures bucket, and Profile server credentials
were absent locally. This evidence does not complete the real two-browser
persistent-storage journey or task #58.

## Current local CORS configuration

The integration-completion checkpoint now includes localhost:5175 and localhost:5177
in the Profile Development allowlist. The earlier process override is no longer
required for the normal Development launch. Production origins still need explicit
configuration. Hosted storage prerequisites remain unfulfilled; see
[consolidated status](milestone-4-dylan-status.md).
