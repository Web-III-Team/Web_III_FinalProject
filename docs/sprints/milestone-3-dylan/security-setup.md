# Configurable security checkpoint — #18

Web3 / Web3Proj exists (project ref `jzshpulziyufhaindhhg`). Both APIs have Development issuer/audience configuration and the local client has an ignored `.env.local` containing the project URL, publishable key and public OAuth client ID. Production settings remain environment-supplied. The trusted role hook is installed, SQL-tested and enabled; the Site URL is `http://localhost:5175/`. The OAuth server is enabled with `/oauth/consent`; dynamic client registration is disabled. `Club Events Local` is registered as a public client with only `http://localhost:5175/oauth/callback`. No Google or Microsoft provider is needed for this email/password demonstration. See `database/registration-attendance/README.md` for the hook and verification details.

On November 4, 2026, HTTPS discovery returned the expected issuer and JWKS endpoint; JWKS exposed an ES256 verification key. No application tables exist yet. The client production build passed; backend regression results are recorded below. The publishable key is intentionally not committed.

## Local fallback without Supabase

Use the API/client startup commands in README.md. With auth settings blank, `/health` is public and `/access` rejects requests with 401. The client shows sign-in setup pending. There is no fake login or production test-token issuer.

## Fill in later

| Location | Setting | Value to provide |
|---|---|---|
| Each API process environment | Auth__Authority | Exact HTTPS token issuer, normally https://YOUR-PROJECT.supabase.co/auth/v1 |
| Each API process environment | Auth__Audience | Exact API-accepted audience issued by the provider; commonly authenticated for Supabase user tokens, verify before setting |
| src/ClubEvents.Client/.env.local | VITE_SUPABASE_URL | Real project HTTPS URL |
| src/ClubEvents.Client/.env.local | VITE_SUPABASE_PUBLISHABLE_KEY | Public sb_publishable_ key, never a secret/service-role key |
| src/ClubEvents.Client/.env.local | VITE_OAUTH_CLIENT_ID | Public client ID for the registered public OAuth app; local value is `8111df4d-10a8-4a97-836a-70a0f8a605b5` |
| Client, optional | VITE_REGISTRATION_API_URL / VITE_ATTENDANCE_API_URL | Local defaults or HTTPS API addresses |
| Each API, for a different client origin | Client__AllowedOrigins__0 | Exact trusted origin; local Development default is http://localhost:5175 |

Restart APIs/Vite after configuration changes. These are templates, not real credentials. Client environment variables are bundled into public JavaScript. Legacy anon JWT keys are not accepted by this client configuration guard; use a publishable key.

Configure production redirects separately. The project uses an asymmetric ES256 signing key and publishes HTTPS discovery at issuer/.well-known/openid-configuration and its public signing-key endpoint. The framework obtains and refreshes keys; never copy private signing keys into the APIs.

Issue a top-level user_role claim through the installed server-controlled custom access-token hook. Accepted values are student, organizer, staff. Assign `app_metadata.user_role` only through an administrator-controlled path; never derive access rights from editable user_metadata. Ordinary Supabase role=authenticated alone grants no application permissions here. No application user or role assignment exists yet.

## Authorization flow

Resource owner: the signed-in student/organizer/staff member. Client: the React public client. Authorization server/token issuer: Supabase Auth, using its email/password sign-in in the consent UI. Resource servers: Registration.Api and Attendance.Api.

The SDK starts authorization-code flow with PKCE, retains the verifier, exchanges the callback code once, and manages the browser session. Callback code/error parameters are removed from the URL. The client sends the Supabase access token, not the upstream Google/Microsoft token, in Authorization: Bearer when calling /access. It never submits provider passwords or a client secret to our APIs. API authorization is independent of UI state.

## Validation settings and actual endpoint mapping

Both APIs use Microsoft's JWT bearer handler with signature/signing-key, issuer, audience, lifetime and required-expiration checks. Signed tokens are required; clock skew is 30 seconds. HTTPS metadata is always required. Missing, HTTP, or incomplete authority/audience configuration denies authentication. Claim-name mapping is disabled; subject comes from one non-empty UUID sub, not request fields or X-User-Id. Ambiguous user_role claims are denied.

| Actual endpoint | Authorization |
|---|---|
| GET /health, both APIs | Explicitly anonymous; process liveness only |
| GET /access, Registration | registration.access: validated identity + student/organizer/staff |
| GET /access, Attendance | attendance.access: validated identity + student/organizer/staff |

/access returns only the caller's validated subject and available operation names. A default fallback policy protects accidentally unannotated endpoints. Every future business endpoint must still declare its specific named policy.

| Named operation policy | Required top-level user_role |
|---|---|
| registration.read, registration.write | student, organizer, staff |
| registration.manage | organizer, staff |
| attendance.read | student, organizer, staff |
| attendance.write, attendance.manage | organizer, staff |

These are application permission names backed by claims, not provider-issued OAuth scopes. This uses the assignment's claims-based policy option. An unrelated scope claim cannot replace a missing role. Planned business endpoint mapping is in contracts.md. Record ownership and staff event authorization must be implemented with those business endpoints; the role mapping alone is insufficient. No service-to-service bypass exists.

## Verification

- Backend build: zero warnings and errors.
- Registration: 2 unit and 46 integration tests passed. Attendance: 2 unit and 42 integration tests passed. The complete solution ran 128 passing tests with four pre-existing Feedback database tests skipped; the full solution build passed with zero warnings/errors.
- Real bearer-handler tests use isolated RSA keys and static test-provider metadata. Cases cover missing, malformed, unsigned, bad-signature, expired, wrong-issuer and wrong-audience tokens; missing/invalid subject; absent/unknown/duplicate roles; untrusted user_metadata; unrelated scope; allowed roles; operation-level denial/success; public health; and missing provider configuration.
- Named operation policies are exercised on test-only routes and the actual business endpoints. HTTP tests cover role denial, ownership, dependency failure, and successful operations. Live authenticated browser-to-API testing remains outstanding.
- The initial test host incorrectly applied fallback authorization before public route matching. Isolating its policy probes under /__tests fixed this; the full suite was rerun successfully.
- Five OAuth client tests and seven React form tests passed; TypeScript/Vite built successfully. The browser successfully followed authorization code + PKCE from the app to the local consent page with a Supabase authorization ID. OIDC discovery and ES256 JWKS were verified. The consent page awaits an application account.
- Callback exchange, refresh/sign-out, live permission assignment and authenticated browser-to-API calls remain unverified until a test user is created and assigned a trusted role.

## Commits and gates

36c1f26: approved scope/plan. 9dadc25: backend security and tests. 26c4f85: PKCE client and setup placeholders. Documentation is committed separately.

Keep #18 open until a real user completes sign-in, callback, and API authorization checks. Dylan's code review and ongoing app testing are recorded in [Gate 2 review](gate-2-review.md); teammate PR approval remains pending. Copilot Agent-mode evidence remains outstanding. No branch push or PR was performed.

## Official setup references

- [PKCE flow](https://supabase.com/docs/guides/auth/sessions/pkce-flow)
- [Trusted custom role claims](https://supabase.com/docs/guides/api/custom-claims-and-role-based-access-control-rbac)
- [OAuth server getting started](https://supabase.com/docs/guides/auth/oauth-server/getting-started)
- [JWT signing keys](https://supabase.com/docs/guides/auth/signing-keys)
- [OIDC discovery](https://supabase.com/docs/guides/auth/oauth-server/getting-started)
