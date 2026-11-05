# Clubs and Events security checkpoint

Work item: [#24](https://github.com/Web-III-Team/Web_III_FinalProject/issues/24). Depends on foundation #23. Owner: Felipe.

This checkpoint adds local bearer validation and authorization probes. It does not implement club/event operations or complete live identity-provider integration.

## Identity flow and trust

The intended public client is the team's React application. The resource owner is the signed-in user. Supabase Auth is the selected authorization server; Google and Microsoft are the external sign-in providers. Clubs.Api and Events.Api are resource servers. The client must use authorization-code flow with PKCE, obtain the Supabase access token and send `Authorization: Bearer <access_token>` over HTTPS to each API. No client secret or provider password belongs in React or either API.

Each API uses ASP.NET Core's JWT bearer handler, not manual token decoding. Signature, issuer, audience, expiration, and lifetime are validated. Signing metadata must be retrieved over HTTPS from the configured provider. Claims retain their original names. The current subject is obtained only from the validated `sub` claim and must be nonblank.

The policies below use the trusted top-level `user_role` claim, matching the team's current direction. The provider must assign this claim under administrative control. Editable `user_metadata`, request bodies, query strings, and custom identity headers cannot grant privileges. A generic Supabase `role=authenticated` claim does not grant an application role. Real provider-side claim issuance still needs configuration and verification.

## Configuration

Set both `Auth__Authority` and `Auth__Audience` in the local environment or another configuration provider. Authority must be an absolute HTTPS provider authority; audience must match the issued access token's intended resource audience. Neither setting is a signing secret. Do not invent production values, commit keys, or use Supabase service-role keys as user bearer tokens.

If both settings are absent/blank, the host can still start for health checks, but protected access is rejected. Partial or invalid provider configuration is an error. There is no authentication bypass, automatic test issuer, or fallback login. Tests supply temporary signing keys and static metadata only inside the test host while retaining the production bearer handler.

## Endpoint-to-policy map

| API | Endpoint | Named policy | Required trusted user_role |
|---|---|---|---|
| Both | GET /health | Explicitly anonymous | None |
| Clubs | GET /access | ClubsRead | student, organizer, staff |
| Clubs | POST /access | ClubsAdmin | staff |
| Events | GET /access | EventsRead | student, organizer, staff |
| Events | POST /access | EventsWrite | organizer, staff |
| Clubs | POST /clubs | ClubsAdmin | staff |
| Clubs | GET /clubs/{id} | ClubsRead | student, organizer, staff |
| Clubs | POST /clubs/{id}/organizers | ClubsAdmin | staff |
| Clubs | PATCH /clubs/{id}/status | ClubsAdmin | staff |
| Clubs | GET /clubs/{id}/organizers/{organizerId}/eligibility | ClubsRead | student, organizer, staff |
| Events | POST /events | EventsWrite plus actor/organizer match and club eligibility | organizer, staff |
| Events | GET /events/{id} | EventsRead plus owner/staff for nonpublished events | student, organizer, staff |
| Events | PUT /events/{id} | EventsWrite plus owner, draft and expected version | organizer, staff |
| Events | POST /events/{id}/publish | EventsWrite plus owner, draft, expected version and eligibility | organizer, staff |
| Events | POST /events/{id}/cancel | EventsWrite plus owner and guarded/idempotent cancellation | organizer, staff |

All named policies require an authenticated token and nonblank subject. `/access` is a policy verification operation, not a business write: it returns the service, validated subject and exercised policy without accessing persistence. Missing/invalid tokens produce 401; valid tokens lacking the required subject/role produce 403. Health reports host liveness, not provider/database readiness. Swagger is Development-only. Future business endpoints must be explicitly classified as public or protected when introduced.

These role boundaries are provisional until team contract review. They do not establish resource ownership. An organizer role alone will not authorize modifying another organizer's event: business features must additionally enforce club assignment, event ownership and agreed staff delegation. Authenticated service-to-service calls also need an agreed token/permission contract before live integration.

## Verification and remaining work

The automated suites exercise the real JWT bearer handler with temporary RSA signatures and static issuer metadata, including token-validation failures, role-policy failures, permitted access and anonymous health. Passing local tests does not prove live provider discovery/JWKS, key rotation, Google/Microsoft login, PKCE redirects, browser sessions or actual role issuance.

React/login integration remains coordinated with Dylan's client work. Real Supabase configuration, both social providers, HTTPS browser-to-API flow, ownership enforcement on business operations, dependency-call credentials, and teammate approval remain outstanding.

Verified November 5, 2026: solution build passed with zero warnings/errors. Full tests: 108 passed, zero failed, four existing Feedback PostgreSQL tests skipped because isolated connections are absent. Each Clubs/Events suite contains eight foundation cases and 28 security cases. Test keys and discovery metadata exist only in test fixtures; production token-validation flags remain in force.

The first test run caught an OpenAPI security-reference defect in both APIs. Fixed: document filters now bind the Bearer reference to the actual OpenAPI document, and both documentation tests pass without weakening assertions. A separate read-only Codex review following the repository review-agent instructions found no additional actionable security defects. This is agent review, not human or teammate signoff.

Live local HTTP checks passed with provider settings blank: each service returned health 200, rejected missing and invalid bearer tokens with 401, and exposed the expected Bearer requirement in Development Swagger. Both temporary hosts were stopped afterward. Real signed-token acceptance was verified in-process with the framework handler and test-only keys, not against a live Supabase issuer. HTTPS was not smoke-tested.
