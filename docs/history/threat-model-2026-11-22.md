# Milestone 4 threat model and configuration

> **Current manual-test status (reported November 22):** Dylan confirms the two-browser behavior checklist passed: independent sign-ins, upload/replacement visibility, cross-user denial and isolated sign-out. The demo is **no longer skipped**. Storage mode, tested revision and screenshot artifacts were not supplied. See [human test record](milestone-4-human-demo-record.md). Earlier skipped/unexecuted statements below describe previous checkpoints only. The 16 automated database skips remain unchanged.

Owner: Dylan. Updated November 22, 2026. Work item #37; tasks #59–#62.
Reviewers required: Jaden and Felipe. Status: draft for peer review.
Code evidence: security checkpoint `c893574`, profile client `acd7ae2`,
Milestone 4 contract baseline `dd588ef`. No new security test run is claimed here.

## Scope, assets and trust boundaries

Assets: access/refresh tokens, private profile images and profile references,
application records, database credentials, and the server's privileged Storage key.
Actors: unauthenticated visitors, authenticated account owners, other members,
organizers/staff, administrators, and a compromised browser or upstream service.

The browser crosses an HTTPS boundary to the authorization server and separately
to each API. APIs validate tokens independently. A caller's role does not imply
ownership of another user's profile. Profile.Api alone may access private object
storage and its owned profile schema; clients must not access those stores.
Inter-service HTTP calls cross another authorization boundary and forward the
caller's token only to an explicitly configured, trusted provider. No cross-service
SQL access or shared database ownership is introduced.

The Profile backend and its storage/persistence checks are planned at this branch
baseline, not implemented or verified here. In-memory tests demonstrate behavior,
not persistent cross-device storage, production TLS or provider configuration.

## Threats, mitigations and evidence

“Verified” below means a cited local test passed in an earlier checkpoint.
“Pending” means planned verification, with no result claimed. Manual identifiers
refer to the reproducible procedures below.

| ID / threat | Required mitigation and current limitation | Verification |
|---|---|---|
| T01 Forged, expired or misdirected JWT | Framework bearer validation checks signature, issuer, audience and expiry; missing auth configuration denies protected access. Registration/Attendance use 30-second clock skew. | Verified locally: [security suites](../tests/Registration.IntegrationTests/SecurityEndpointTests.cs), [Attendance suite](../tests/Attendance.IntegrationTests/SecurityEndpointTests.cs) and business-route tests T05. Live provider: M01 pending. |
| T02 Role spoofing or privilege escalation | Use trusted top-level user_role and one nonempty GUID subject; never trust user_metadata, custom identity headers or a submitted student ID. APIs enforce named policies independently of UI controls. ProfileOwner requires identity/ownership, not a role. | Verified Registration/Attendance claim rejection and ownership: security suites and [business tests](../tests/Registration.IntegrationTests/BusinessEndpointTests.cs). All-service audit #38 and Profile owner tests #65 pending. |
| T03 Read/replace someone else's picture by changing route ID | ProfileOwner compares validated sub to userId on every profile/image operation; return 403 and preserve data. Private bucket and database credentials remain server-only. | Profile backend tests #51/#65 and cross-device #57 pending; M02. No frontend check substitutes for this API rule. |
| T04 OAuth callback interception/replay | Authorization code with PKCE, state validation and exact registered callback; no browser client secret. Remove callback parameters after exchange. | Verified [OAuth tests](../src/ClubEvents.Client/tests/oauth.test.mjs); real callback M01 pending. |
| T05 Token disclosure or forged dependency success | Forward bearer only to trusted configured API URLs; disable redirects; timeout and fail closed on unavailable/malformed/mismatched responses. Map upstream denial to safe 403. | Verified [Registration lookup tests](../tests/Registration.IntegrationTests/EventPlanningSecurityTests.cs), [Attendance lookup tests](../tests/Attendance.IntegrationTests/EventPlanningSecurityTests.cs). F1/F2 fixed locally. Localhost HTTP exception still lacks environment restriction; audit follow-up. |
| T06 Executable, misleading, malformed or oversized upload | Server validates JPEG/PNG type, magic bytes and parsed dimensions; 1–2,097,152 bytes inclusive; ignore client filename and generate storage keys. Client validation is convenience only. | Backend validator tests #47 and integration #51 pending; client boundary tests verified in [profile tests](../src/ClubEvents.Client/tests/profile.test.tsx). M03 pending. |
| T07 Image leakage through public storage links, caches or content sniffing | Private bucket; API authorizes and streams bytes with private/no-store and nosniff. Profile response contains only API route. No token in image URLs. Browser uses authenticated fetch and revocable blob URL. | Client destination/cache/blob tests verified in profile tests and [adapter tests](../src/ClubEvents.Client/tests/profile-api.test.ts); backend headers/private bucket M02 pending. |
| T08 Partial upload/save failure or lost update corrupts profile | Upload new object, save reference, then delete old object; failed save preserves profile and cleans new object best effort. Log cleanup outcome without keys. Concurrent update ordering/cleanup needs a documented backend policy. | #51 persistence/storage-failure tests and Jaden review pending; M04. Do not claim orphan-free storage from client tests. |
| T09 Signed-out account's picture reappears after a late response | Abort requests, revoke blob URLs, remount private state on account/token changes; clear application session on local sign-out. | Verified pending-response/account-switch tests and [sign-out storage tests](../src/ClubEvents.Client/tests/profile-signout.test.tsx). M05 checks real browsers. |
| T10 Token theft through XSS or logs | Avoid unsafe HTML, token URLs/logs and untrusted image links; restrict origins, dependencies and deployment CSP. Browser-accessible sessionStorage remains vulnerable to same-origin malicious script. | Client tests verify no token URL; M06 inspects logs/build/network. Deployment CSP and full XSS audit pending; sessionStorage is not an XSS defense. |
| T11 Overbroad sign-out or copied credentials masquerade as device sync | Devices authenticate independently; share persistent profile data, not sessions. Local sign-out clears A; it must not require B to reuse A's token. Already-issued tokens may remain usable until expiry. | Local sign-out tests verified; actual independent-token API journey #36 and M05 pending. |
| T12 Secrets committed or exposed in Vite/build/runtime errors | Inventory and rotation below; server-only privileged keys, ignored local files, safe error responses and staged diff review. User-secrets is local development storage, not an encrypted vault. | Exact safe lookup error tests verified; M06/M07 pending for deployed configuration, logs and full staged/history inspection. |
| T13 Storage/DB privileges bypass profile ownership | Private bucket, restricted server credentials, API ownership checks before I/O, no browser privileged keys. Service-role credentials bypass RLS, so possession is high impact. | Profile implementation #34, audit #38 and M02/M07 pending. |
| T14 Resource exhaustion from images/slow dependencies | Bound multipart/request size as well as accepted file size; short dependency timeouts and cancellation. Add appropriate host rate limits and image dimension/resource limits. | Client size checks/lookup timeout tests verified. Backend request limits/dimensions/rate limiting need Jaden/Felipe audit; M03. Header parsing alone does not prove a complete valid image decode. |
| T15 New endpoints accidentally public / permissive browser origin | Explicit endpoint-policy matrix, fallback authorization where appropriate, exact CORS origins. CORS limits browsers; it does not authenticate a caller. | Registration/Attendance fallback and policy tests verified; all-service F5/F8 audit #38 pending. M08. |

## Sessions and device lifecycle

The application uses oidc-client-ts with sessionStorage for its OAuth user/state,
and a separate Supabase authorization-UI session. A device must perform its own
sign-in and callback; never export either store or tokens to another browser.
The profile is durable server data, while the downloaded blob is disposable UI state.

Current local sign-out stops silent renewal, removes the OIDC user and clears the
application's access state, then requests Supabase signOut with scope local. A
provider outage can leave the provider login session available, even after local
application access is cleared; the UI reports that limitation. Global sign-out is
not the current UI action and must not be claimed. It affects provider sessions,
not an immediate revocation guarantee for every previously issued access JWT.

JWT validity is bounded by the provider-issued exp, with API clock skew. The real
project's configured token lifetime was not inspected in this checkpoint; record
its actual value during M01 instead of assuming a default. Session duration,
refresh-token validity and access-token lifetime are distinct. Our APIs currently
validate JWTs without checking each request against a revocation/session database.
A copied, unexpired access token may therefore survive sign-out until expiry.
Administrative revocation, short lifetimes and incident response need deployment
policy; tests clearing browser storage do not prove token revocation.

References: [Supabase sessions](https://supabase.com/docs/guides/auth/sessions)
and [sign-out behavior](https://supabase.com/docs/guides/auth/signout).

## Configuration and secrets inventory

No values below are real credentials. Use this inventory with
[the contract inventory](milestone-4-contracts.md), not as evidence that a host is configured.

| Values | Classification / owner | Local / tests / deployed store | Rotation or change |
|---|---|---|---|
| ConnectionStrings:Registration, :Attendance | Secret; Dylan | API user-secrets / fake config / host secret settings injected as ConnectionStrings__Registration or __Attendance | Rotate database role password, update all dependent hosts/developer stores, restart/recycle pools and verify. |
| ConnectionStrings:ClubsDb, :EventsDb | Secret; Felipe | Same server-only pattern | Rotate database credentials and update consumers of that role. |
| ConnectionStrings:VenuesDb, :FeedbackDb, :ProfileDb | Secret; Jaden | Same server-only pattern; Profile implementation pending | Rotate role password and update only intended hosts; verify TLS and least privilege. |
| Supabase:ServiceRoleKey | Highly privileged secret; Jaden | Profile.Api user-secrets / fake image store / host secret settings Supabase__ServiceRoleKey | Rotate/revoke the appropriate key in Supabase; update host/developer stores; restart and verify old-key failure. Legacy service_role JWT key rotation differs from independently revocable secret keys; use actual key-type procedure. |
| Access and refresh tokens, authorization codes, PKCE verifier | Sensitive per-session material; identity owner | Browser SDK session/state stores; test-only tokens; never source, profile rows, URLs or logs | Remove local session; revoke appropriate provider sessions/refresh access on compromise; access JWT expiry limitation still applies. |
| Provider signing private keys | Secret; identity-provider administrator | Identity provider only, never client/API configuration | Follow provider signing-key rotation, JWKS refresh and retirement procedure; verify trusted/untrusted keys. Do not assume rotating a client API key rotates JWT signatures. |
| Google/Microsoft client secrets, if enabled | Secret; provider administrator | Provider-side configuration only / mocked / provider secret store | Rotate with provider and update Supabase configuration; not browser VITE_ variables. |
| Auth:Authority, :Audience; Supabase:Url, :BucketName | Public configuration; each service owner | Nonsecret settings / isolated fixture / environment | Change deliberately and verify issuer/audience/private bucket. No automatic fallback. |
| Services:Clubs:BaseUrl, EventPlanning:BaseUrl, Registration:BaseUrl, ATTENDANCE_API_URL | Trusted routing configuration; consumer owner | Nonsecret server config / handlers / environment | Change trusted destination and validate TLS, forwarded token audience/policies and failure handling. |
| Client:AllowedOrigins; Cors:AllowedOrigins | Nonsecret security configuration; API owner | Exact development origin / fixture / exact HTTPS deployment origin | Update allowlist with callbacks; never wildcard credential access. |
| *:UseInMemory | Nonsecret mode; API owner | Explicit development setting / fake stores / disable for persistent demo/deployment | Confirm real persistence; no fallback after a DB failure. Guard consistency across services still needs audit. |
| VITE_SUPABASE_URL, VITE_SUPABASE_PUBLISHABLE_KEY or VITE_SUPABASE_ANON_KEY, VITE_OAUTH_CLIENT_ID, VITE_*_API_URL | Public browser config; frontend owner | Ignored .env.local / fixture / build-time public config | Update public keys/URLs/client ID and rebuild/redeploy; public keys never grant private owner access by themselves. |

Registration/Attendance now have UserSecretsId. Other APIs' setup remains F7 owner
work; do not assume user-secrets works until their project declares its ID.
Never run user-secrets list or print environment values in shared review logs.
Use local configuration editors or approved secret-injection tools to enter values;
never paste credentials into chat, screenshots, issue bodies, or commands saved to
shared shell history. Restrict access to developer machines and deployment settings.
Only public configuration is allowed under VITE_: those values are bundled into JS.

If a secret is exposed: revoke/rotate first, update stores and verify, inspect
access logs, then coordinate history/artifact cleanup. Deleting the current file
alone does not revoke a secret or erase Git history. Preserve audit evidence in a
restricted location. See [Supabase key classifications](https://supabase.com/docs/guides/api/api-keys).

## Reproducible manual verification (all pending)

Use an isolated test account/database/private bucket, record commit/environment,
operator, date, expected and actual result. Do not capture token/key values.
These procedures complement automation and cannot replace required API tests.

- **M01 Real identity:** independently sign in through the configured provider,
  complete PKCE callback, then call a protected API. Record issuer/audience and
  configured access-token lifetime without recording token contents. Verify logout,
  callback cleanup and expiry behavior; compare actual results with local tests.
- **M02 Private picture boundary:** upload as A; independently sign in as B and
  request A's profile and picture, then attempt replacement. Expect 403 and original
  bytes/reference unchanged. Verify anonymous direct bucket/object access fails,
  and API download supplies private/no-store, nosniff and correct image type.
- **M03 Upload boundaries:** use valid JPEG/PNG, exactly 2 MB, 2 MB plus one byte,
  empty data, SVG, mismatched MIME and malformed headers. Assert status/error code
  per contract and unchanged saved image after rejection. Verify host multipart
  limits still allow an exactly-2-MB file plus envelope; measure safe dimension limits.
- **M04 Failure consistency:** in a test environment inject object-upload failure,
  then DB-save failure after upload. Expect safe 503, previous picture intact,
  best-effort cleanup of new object and sanitized cleanup logging. Exercise two
  concurrent replacements and verify reference/object consistency under documented policy.
- **M05 Cross-device:** A and B independently sign in as the same test user. Upload
  on A; retrieve identical bytes/updatedAt on B; replace on A and refresh B. Sign
  out A; confirm its OIDC user and authorization-UI session are cleared, no picture
  returns after pending requests, and refresh cannot access the picture without a
  new sign-in. B remains usable. Record actual behavior; do not share tokens.
- **M06 Exposure:** inspect developer network URLs, console/server/proxy logs,
  rendered source and production bundles using test-only data. Expect no bearer
  token in profile/image URLs, response errors or logs; no privileged key in bundles.
  Inspect staged diffs and relevant Git history with an approved secret scanner;
  record tool/version/scope and redacted results. This document is not a scan result.
- **M07 Configuration rotation:** inspect actual bucket privacy and per-schema
  permissions; verify DB TLS certificates and API HTTPS. Rotate an isolated test
  credential, update its intended store and confirm success with the new value
  and rejection of the old one. Do not rotate production credentials for this demo.
- **M08 Origins and policies:** run the client on the configured origin and verify
  authenticated calls; from a different origin verify it is not allowed. Run the
  endpoint matrix audit; public routes stay intentionally public and protected
  operations still reject insufficient claims when called outside a browser.

## Results, residual risk and review

Historical local results: security checkpoint 466 backend passed, 0 failed,
16 database tests skipped; profile checkpoint 35 client passed, 0 failed,
0 skipped and successful production build with a bundle warning. This documentation
checkpoint does not rerun or extend those results. Live procedures above remain
unexecuted. Backend image tests, Profile owner tests, provider/consumer contract
suite, and cross-device journey remain dependencies owned as in the work split.

Open findings F3–F8 from the contract baseline remain subject to Felipe's audit;
F1/F2 and Registration/Attendance's F7 portion have local fixes, not yet peer-approved
or merged. Additional residuals include XSS/session theft, unbounded image dimensions,
concurrent cleanup policy, deployment rate limits/CSP, and environment restriction
of localhost HTTP. These are review items, not silently accepted mitigations.

- Jaden accuracy review: pending (name/date/commit/PR evidence).
- Felipe accuracy review: pending (name/date/commit/PR evidence).
- Each PR needs another teammate's approval before merge. No pre-merge signoff is
  invented or inherited from Milestone 3's informal review statement.

## November 22 Profile dependency update

After this model's original baseline, Jaden's Profile implementation at `b5aef9d`
was locally integrated into Dylan's working branch. The backend is now available
locally, and `tests/Profile.E2ETests` contains three passing API-level journey cases
using separately issued test tokens and shared in-memory stores. This does not
verify live storage or persistent device access. The original table remains a
record of its baseline; the [journey record](milestone-4-cross-device-verification.md)
updates T03/T07/T09/T11 verification scope. Formal peer review and real manual
checks remain pending. Profile.Api's default origin is 5177; the actual client
runs on 5175 and requires the documented CORS override.

## Review correction — November 22

The later review checkpoint fixed the Event Planning loopback-HTTP exception in
Registration/Attendance: it is now restricted to Development/Testing. See
[the review record](milestone-4-dylan-review.md) and the services' DependencyAddressTests.
Those tests passed; the earlier residual-risk statements remain dated baseline
observations. This is not a claim that every other consumer's URL handling was audited.

## Latest code integration

Jaden's latest work through b55b91e is now included. His Feedback verification,
Venue role/fallback/CORS controls and Profile backend are covered by the combined
run recorded in [current status](milestone-4-dylan-status.md). This updates the
older baseline findings; it does not verify live bucket/database/TLS or replace
required peer accuracy review. Profile's local 5175 CORS mismatch is fixed and tested.

## Hosted follow-up

The [hosted verification record](milestone-4-hosted-profile-verification.md) confirms
Profile schema/private bucket provisioning and SQL constraint checks. Real
API/Storage credentials and two-browser login were unavailable; the user directed
skipping that remaining demo if autonomous completion was not possible. No live
journey success or course waiver is claimed. The provider security advisor also
reported leaked-password protection disabled; its remediation and owner follow-up
are recorded there.
