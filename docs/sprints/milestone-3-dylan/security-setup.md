# Configurable security checkpoint — #18

Web3 / Web3Proj now exists (project ref `jzshpulziyufhaindhhg`). Both APIs have Development issuer/audience configuration and the local client has an ignored `.env.local` containing the project URL and publishable key. Production settings remain environment-supplied. The trusted role hook is installed, SQL-tested and enabled; the Site URL is `http://localhost:5175/`. Live social login and administrator role assignment are still pending. See `database/registration-attendance/README.md` for the hook and verification details.

On November 4, 2026, HTTPS discovery returned the expected issuer and JWKS endpoint; JWKS exposed an ES256 verification key. No application tables exist yet. The client production build passed; backend regression results are recorded below. The publishable key is intentionally not committed.

## Run now, without Supabase

Use the API/client startup commands in README.md. Leave Auth:Authority/Auth:Audience and the client Supabase variables blank. /health is public; /access rejects requests with 401. The client shows Sign-in setup pending and disables Google/Microsoft buttons. There is no fake login or production test-token issuer.

## Fill in later

| Location | Setting | Value to provide |
|---|---|---|
| Each API process environment | Auth__Authority | Exact HTTPS token issuer, normally https://YOUR-PROJECT.supabase.co/auth/v1 |
| Each API process environment | Auth__Audience | Exact API-accepted audience issued by the provider; commonly authenticated for Supabase user tokens, verify before setting |
| src/ClubEvents.Client/.env.local | VITE_SUPABASE_URL | Real project HTTPS URL |
| src/ClubEvents.Client/.env.local | VITE_SUPABASE_PUBLISHABLE_KEY | Public sb_publishable_ key, never a secret/service-role key |
| Client, optional | VITE_REGISTRATION_API_URL / VITE_ATTENDANCE_API_URL | Local defaults or HTTPS API addresses |
| Each API, for a different client origin | Client__AllowedOrigins__0 | Exact trusted origin; local Development default is http://localhost:5175 |

Restart APIs/Vite after configuration changes. These are templates, not real credentials. Client environment variables are bundled into public JavaScript. Legacy anon JWT keys are not accepted by this client configuration guard; use a publishable key.

Provider owner must enable Google and Microsoft (Azure) sign-in, register their provider callbacks, and allow the client redirect http://localhost:5175/ for local testing. Configure production redirects separately. Use asymmetric token signing and verify HTTPS discovery at issuer/.well-known/openid-configuration and its public signing-key endpoint before integration. The framework obtains and refreshes keys; never copy private signing keys into the APIs.

Issue a top-level user_role claim through a trusted server-controlled custom access-token hook. Accepted values are student, organizer, staff. Do not allow users to promote themselves, and never derive access rights from editable user_metadata. Project provisioning, role assignment and hook installation are not performed by this checkpoint. Ordinary Supabase role=authenticated alone grants no application permissions here.

## Authorization flow

Resource owner: the signed-in student/organizer/staff member. Client: the React public client. Authorization server/token issuer: Supabase Auth, using Google/Microsoft as upstream identity providers. Resource servers: Registration.Api and Attendance.Api.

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
- Full suite: 106 passed, zero failed, four pre-existing Feedback PostgreSQL tests skipped. New unit-test projects remain empty scaffolds.
- Each service now has 35 passing integration cases: eight foundation cases plus 27 security cases.
- Real bearer-handler tests use isolated RSA keys and static test-provider metadata. Cases cover missing, malformed, unsigned, bad-signature, expired, wrong-issuer and wrong-audience tokens; missing/invalid subject; absent/unknown/duplicate roles; untrusted user_metadata; unrelated scope; allowed roles; operation-level denial/success; public health; and missing provider configuration.
- Named operation policies are exercised on test-only routes installed by the test host. Those routes are not in production, and do not prove future business endpoint/ownership behavior.
- The initial test host incorrectly applied fallback authorization before public route matching. Isolating its policy probes under /__tests fixed this; the full suite was rerun successfully.
- npm install reported zero vulnerabilities. TypeScript and Vite production build passed. Browser verified setup-pending message, disabled provider buttons and service navigation without configuration.
- Real Google/Microsoft callback, refresh/sign-out, discovery/JWKS rotation, live permission assignment and authenticated browser-to-API calls remain unverified until a provider exists.

## Commits and gates

36c1f26: approved scope/plan. 9dadc25: backend security and tests. 26c4f85: PKCE client and setup placeholders. Documentation is committed separately.

Keep #18 open. Human review of this security change and teammate PR approval remain pending; Dylan's earlier foundation review does not imply review of this later code. Copilot Agent-mode evidence remains outstanding. No deployment, provider provisioning, secret creation, branch push or PR was performed.

## Official setup references

- [PKCE flow](https://supabase.com/docs/guides/auth/sessions/pkce-flow)
- [Trusted custom role claims](https://supabase.com/docs/guides/api/custom-claims-and-role-based-access-control-rbac)
- [Microsoft provider setup](https://supabase.com/docs/guides/auth/social-sign-in/auth-azure)
- [JWT signing keys](https://supabase.com/docs/guides/auth/signing-keys)
- [OIDC discovery](https://supabase.com/docs/guides/auth/oauth-server/getting-started)
