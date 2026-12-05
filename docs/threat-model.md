# Milestone 4 threat model and configuration

Updated 2026-11-30 by the owning team for incoming-review response #99. Runtime baseline: `9750ecbd01b448759af78c6f7d2da6cce9653cbf` on feature/milestone-4-security. Documentation/guidance changes do not implement missing controls. [Original baseline/history](history/threat-model-2026-11-22.md) is retained separately.

**Status:** Profile backend, repository/storage adapters, endpoint policies, upload validation and automated tests are implemented. Live runtime database/Storage integration, production TLS and complete browser evidence are not thereby verified. Dylan's earlier two-browser behavior report remains **human-reported passed, not skipped**; its exact SHA, storage mode and success screenshots were not supplied. [Human record](milestone-4-human-demo-record.md). The independent incoming review did not repeat that live journey.

Reviewers required by #37: Jaden and Felipe; their final accuracy approval is not inferred from this update. [Incoming-review triage](milestone-4-incoming-review-response.md) distinguishes proposed fixes from deferred work. [Current evidence](evidence/milestone-4-peer-response/README.md) records fresh validation without overwriting older captures.

## Scope, assets and trust boundaries

Assets: access/refresh tokens, private profile images and references, application records, database credentials and server-only privileged storage keys. Actors: unauthenticated callers, owners, other users, organizers/staff, administrators and compromised browsers/upstream services.

Each API validates bearer tokens and its policies independently. A role does not confer ownership of another account's profile. Profile.Api owns its persistence and private image storage boundary; the frontend uses authenticated API requests, never server storage credentials. Services call configured HTTP providers, not other services' tables. Local HTTP development runs do not establish deployed HTTPS/TLS.

Automated evidence uses local signing keys, repositories and storage doubles. It does not certify real provider permissions, persistent device access or deployment configuration. Hosted schema/bucket SQL checks are narrower evidence: [hosted record](milestone-4-hosted-profile-verification.md).

## Threats, mitigations and evidence

Implemented/tested means the named test covers that behavior; a deferred control remains missing even if other tests pass. Manual M01-M08 below are procedures, not blanket passed checks.

| ID / threat | Implemented control / remaining limitation | Evidence and status |
|---|---|---|
| T01 Forged/expired/misdirected JWT | Signature, issuer, audience and expiry validation; fail closed on missing configuration. | [Registration security](../tests/Registration.IntegrationTests/SecurityEndpointTests.cs), [Attendance security](../tests/Attendance.IntegrationTests/SecurityEndpointTests.cs), [Profile auth](../tests/Profile.IntegrationTests/ProfileAuthTests.cs). Automated; real provider M01 not independently rerun. |
| T02 Spoofed role or identity | Top-level trusted claims and named policies. Profile requires one nonempty GUID sub; Registration/Attendance validate their required identities. Clubs/Events require a nonblank sub at this baseline, not universal GUID validation. Never use user_metadata or client-submitted identity as authority. | [ProfileSecurity](../src/Profile.Api/Security/ProfileSecurity.cs), [Clubs policy](../src/Clubs.Api/Security/ApiSecurity.cs), [Events policy](../src/Events.Api/Security/ApiSecurity.cs), [audit](security-audit.md). Do not claim identical claim rules across services. |
| T03 Cross-user picture read/replace | ProfileOwner checks validated sub against route userId; staff has no ownership override. | [ProfileAuthTests](../tests/Profile.IntegrationTests/ProfileAuthTests.cs), AnotherUser_CannotReadOrReplacePicture_AndPictureIsUnchanged; [journey](../tests/Profile.E2ETests/CrossDeviceJourneyTests.cs). Automated; private hosted access M02 not independently rerun. |
| T04 OAuth interception/replay | Authorization code + PKCE, state validation, exact callback, no public client secret. | [OAuth tests](../src/ClubEvents.Client/tests/oauth.test.mjs); real callback M01 remains separate. |
| T05 Token disclosure/untrusted dependency success | Trusted configured destination, no redirects, timeouts and fail-closed response checks; Registration/Attendance Event Planning HTTP exception limited to Development/Testing. Other consumers require their own audit. | [Registration lookup tests](../tests/Registration.IntegrationTests/EventPlanningSecurityTests.cs), [Attendance lookup tests](../tests/Attendance.IntegrationTests/EventPlanningSecurityTests.cs), [audit](security-audit.md). |
| T06 Misleading/malformed/oversized upload | JPEG/PNG MIME/signature/header checks; 1..2,097,152 bytes; generated storage key, client filename ignored. Declared width and height are each capped at **2048 pixels inclusive** (maximum 4,194,304 declared pixels) before storage access. Header parsing is not a full decode. | [validator tests](../tests/Profile.UnitTests/Domain/ProfileImageValidatorTests.cs), [endpoint tests](../tests/Profile.IntegrationTests/ProfileEndpointTests.cs). Dimension boundaries covered in validator/HTTP tests under #97; live M03 not independently rerun. |
| T07 Public links/cache/sniffing leaks | API-authorized image bytes, private/no-store/nosniff headers, API route in profile response, authenticated browser fetch/revocable blob URL. | [ProfileEndpointTests](../tests/Profile.IntegrationTests/ProfileEndpointTests.cs), GetPicture_AfterUpload_ReturnsSameBytesWithPrivateHeaders; [client tests](../src/ClubEvents.Client/tests/profile.test.tsx). Hosted bucket/runtime boundary remains distinct. |
| T08 Partial failure / lost update | New object upload, reference save, old-object deletion; save failure preserves old profile and best-effort cleanup. Cleanup failure and concurrent/cancelled operations cannot be described as orphan-free storage. | [ProfileFailureTests](../tests/Profile.IntegrationTests/ProfileFailureTests.cs), [service tests](../tests/Profile.UnitTests/Application/ProfileServiceTests.cs). Cancellation-after-upload reconciliation remains a separate known review concern; M04 live/concurrency verification deferred. |
| T09 Late response after sign-out | Abort/revoke/remount private state and clear local application session. | [profile client tests](../src/ClubEvents.Client/tests/profile.test.tsx), [sign-out tests](../src/ClubEvents.Client/tests/profile-signout.test.tsx); human-reported behavior passed, exact live artifacts unavailable. |
| T10 XSS/log token theft | No token image URLs; no unsafe remote picture links; sessionStorage still vulnerable to same-origin malicious script. | [adapter tests](../src/ClubEvents.Client/tests/profile-api.test.ts); full XSS/CSP/log/bundle review M06 not completed here. |
| T11 Device sync confused with copied session | Independently issued test tokens share server data; local sign-out A does not require clearing B. | [CrossDeviceJourneyTests](../tests/Profile.E2ETests/CrossDeviceJourneyTests.cs), implemented automated journey. Human report passed behavior; does not establish persistent-mode restart survival. |
| T12 Secrets exposure | Server-only secret stores; ignored local browser config only public values; generic safe dependency errors. | [failure tests](../tests/Profile.IntegrationTests/ProfileFailureTests.cs), inventory below. Full history/deployed inspection M06/M07 not claimed. |
| T13 Privilege bypass of profile ownership | Owner check before service access, private storage adapter and owned schema; privileged credentials remain server-only. | [ProfileAuthTests](../tests/Profile.IntegrationTests/ProfileAuthTests.cs), [hosted record](milestone-4-hosted-profile-verification.md). Hosted schema/RLS checks exist; live API-to-storage/DB permissions and TLS remain unverified. |
| T14 Resource exhaustion | Accepted byte/request envelope limits and dependency timeouts exist. Declared dimensions capped at 2048 x 2048. **Per-user upload rate limit**: each signed-in user may attempt **10 uploads per sliding 1-hour window** (`ProfileImageRules.MaxUploadsPerWindow` / `UploadWindow`), keyed on the validated token `sub`. Over the limit: 429 `too_many_uploads` with `Retry-After`, and the upload endpoint does not run, so the saved picture is unchanged. The limiter runs after authorization, so anonymous callers get 401 and other users 403 without using the owner's allowance. Invalid files count toward the limit; reads are not limited. Limitation: counts live in each API instance's memory, so N replicas allow up to N × 10 per window and a restart resets counts. A header parser is not a complete decoder. | [endpoint tests](../tests/Profile.IntegrationTests/ProfileEndpointTests.cs), [validator](../src/Profile.Domain/Services/ProfileImageValidator.cs), [request limits](../src/Profile.Api/Endpoints/ProfileEndpoints.cs), [rate-limit HTTP tests](../tests/Profile.IntegrationTests/ProfileRateLimitTests.cs), [limiter unit tests](../tests/Profile.UnitTests/Application/SlidingLogRateLimiterTests.cs). Dimensions [#97](https://github.com/Web-III-Team/Web_III_FinalProject/issues/97) and throttling [#98](https://github.com/Web-III-Team/Web_III_FinalProject/issues/98) automated with a fake clock (no sleeps); no production exhaustion or multi-replica test performed. |
| T15 Accidental public route / overbroad origin | Explicit named policies; Profile fallback requires a usable identity, exact CORS origins. CORS is not authentication. Not every service uses a fallback. | [security audit](security-audit.md), [origin tests](../tests/Profile.E2ETests/ProfileClientOriginTests.cs), Profile auth tests; no production-origin probe here. |

## Sessions and device lifecycle

The application uses oidc-client-ts with sessionStorage for its OAuth user/state,
and a separate Supabase authorization-UI session. A device must perform its own
sign-in and callback; never export either store or tokens to another browser.
In persistent mode the profile is durable server data; in-memory development data disappears on API restart. The downloaded blob is disposable UI state.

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
| ConnectionStrings:VenuesDb, :FeedbackDb, :ProfileDb | Secret; Jaden | Same server-only pattern; Profile EF/storage implementation exists, live runtime integration remains unverified | Rotate role password and update only intended hosts; verify TLS and least privilege. |
| Supabase:ServiceRoleKey | Highly privileged secret; Jaden | Profile.Api user-secrets / fake image store / host secret settings Supabase__ServiceRoleKey | Rotate/revoke the appropriate key in Supabase; update host/developer stores; restart and verify old-key failure. Legacy service_role JWT key rotation differs from independently revocable secret keys; use actual key-type procedure. |
| Access and refresh tokens, authorization codes, PKCE verifier | Sensitive per-session material; identity owner | Browser SDK session/state stores; test-only tokens; never source, profile rows, URLs or logs | Remove local session; revoke appropriate provider sessions/refresh access on compromise; access JWT expiry limitation still applies. |
| Provider signing private keys | Secret; identity-provider administrator | Identity provider only, never client/API configuration | Follow provider signing-key rotation, JWKS refresh and retirement procedure; verify trusted/untrusted keys. Do not assume rotating a client API key rotates JWT signatures. |
| Google/Microsoft client secrets, if enabled | Secret; provider administrator | Provider-side configuration only / mocked / provider secret store | Rotate with provider and update Supabase configuration; not browser VITE_ variables. |
| Auth:Authority, :Audience; Supabase:Url, :BucketName | Public configuration; each service owner | Nonsecret settings / isolated fixture / environment | Change deliberately and verify issuer/audience/private bucket. No automatic fallback. |
| Services:Clubs:BaseUrl, EventPlanning:BaseUrl, Registration:BaseUrl, Services:Attendance:BaseUrl | Trusted routing configuration; consumer owner | Nonsecret server config / handlers / environment | Change trusted destination and validate TLS, forwarded token audience/policies and failure handling. |
| Client:AllowedOrigins; Cors:AllowedOrigins | Nonsecret security configuration; API owner | Exact development origin / fixture / exact HTTPS deployment origin | Update allowlist with callbacks; never wildcard credential access. |
| *:UseInMemory | Nonsecret mode; API owner | Explicit development setting / fake stores / disable for persistent demo/deployment | Confirm real persistence; no fallback after a DB failure. Guard consistency across services still needs audit. |
| VITE_SUPABASE_URL, VITE_SUPABASE_PUBLISHABLE_KEY or VITE_SUPABASE_ANON_KEY, VITE_OAUTH_CLIENT_ID, VITE_*_API_URL | Public browser config; frontend owner | Ignored .env.local / fixture / build-time public config | Update public keys/URLs/client ID and rebuild/redeploy; public keys never grant private owner access by themselves. |

Registration, Attendance, Profile, Venues and Feedback declare UserSecretsId.
Clubs/Events do not at this baseline; use their supported server environment configuration
until that setup gap is addressed. A declared ID is not proof credentials are configured.
Never run user-secrets list or print environment values in shared review logs.
Use local configuration editors or approved secret-injection tools to enter values;
never paste credentials into chat, screenshots, issue bodies, or commands saved to
shared shell history. Restrict access to developer machines and deployment settings.
Only public configuration is allowed under VITE_: those values are bundled into JS.

If a secret is exposed: revoke/rotate first, update stores and verify, inspect
access logs, then coordinate history/artifact cleanup. Deleting the current file
alone does not revoke a secret or erase Git history. Preserve audit evidence in a
restricted location. See [Supabase key classifications](https://supabase.com/docs/guides/api/api-keys).

## Reproducible manual verification (status is per check)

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

## Review gates and current residual work

- Incoming McGill review was received as drafts confirmed by their reviewer; their second-teammate confirmation is still marked pending in the supplied report. Preserve that provenance rather than inventing another approval.
- F1 dimensions are implemented in the M5-07 branch for #97, pending review/merge; the per-user upload rate limit for #98 is implemented on `jaden/milestone-5` (see T14), pending review/merge. F2 threat-model text and F4 guidance are corrected in the response branch, pending teammate review/merge.
- F3 fresh automated evidence is recorded; missing original demo SHA/storage/screenshots cannot be reconstructed. The behavior attestation stays passed, and those evidence fields stay unknown.
- Known earlier Profile cancellation cleanup and multi-part upload concerns remain separate review work; this documentation change does not claim to fix them.
- Jaden accuracy review: pending explicit evidence. Felipe accuracy review: pending explicit evidence. No pre-merge approval is invented. Original baseline notes are in history, not mixed into the current control table.
