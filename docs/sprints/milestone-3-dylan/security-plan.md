# Security plan — #18

Status: approved scope adjustment in chat. Dylan requested configurable mocks/placeholders because no Supabase project exists, then instructed implementation to continue. Commit each completed step.

## Research and decisions

The foundation has public health endpoints only. Jaden's Feedback branch uses a top-level user_role claim with student/organizer/staff values. Use that convention for explicitly named operation policies; do not assume ordinary Supabase login automatically supplies the claim. Provider provisioning remains unverified.

Use real framework JWT bearer validation in production code. Mock only the identity provider in automated tests with temporary RSA keys, issuer and audience. No mock login, production test token endpoint, hardcoded signing secret, or permissive authentication mode.

## File-level implementation and commits

1. Commit this plan and record the provider configuration decision under #18.
2. In each API, add the JwtBearer package; Security/ServiceSecurity.cs for configurable authority/audience, signature/issuer/audience/expiry validation, explicit operation policies, and fail-closed behavior when settings are absent. UseAuthentication precedes UseAuthorization. Add Contracts/AccessResponse.cs and protected GET /access returning validated subject and permitted operations for the client. Keep /health intentionally public. Update appsettings with empty Auth values. Unit subject identity must be a UUID; permission checks read only validated top-level user_role claims. Commit after validation.
3. In each integration test project add SecurityEndpointTests.cs and a test-host fixture using generated RSA keys with the real JWT handler. Test missing/malformed/unsigned/bad-signature/expired/wrong-issuer/wrong-audience tokens, missing identity, missing/unrecognized roles, each permitted role, wrong operation permission, public health, and absent configuration. Test-only routes exercise each named policy; business routes do not exist yet. Never represent these as tests of future domain endpoints. Commit with backend after tests pass.
4. In ClubEvents.Client add the Supabase SDK; auth/client.ts, auth/AuthProvider.tsx and auth/AuthPanel.tsx. Configure PKCE Google/Microsoft sign-in, session handling, single callback exchange, sign-out and token-bearing /access calls. With blank provider config, show setup-needed state and leave login disabled. Add public VITE_SUPABASE_URL and VITE_SUPABASE_PUBLISHABLE_KEY placeholders to .env.example. Public publishable key only, never service-role credentials. Commit after build and local browser verification.
5. Document local setup, flow roles, exact claim/policy mapping and test results in security-setup.md; update contracts.md and issue #18 without claiming provider login or ownership checks are complete. Commit documentation checkpoint.

## Proposed policy mapping

| Permission | Trusted user_role values |
|---|---|
| registration.read / registration.write | student, organizer, staff |
| registration.manage | organizer, staff |
| attendance.read | student, organizer, staff |
| attendance.write / attendance.manage | organizer, staff |

All named policies require a validated UUID sub. /access requires a recognized role and returns only the caller's own subject and allowed permission names. Future reads/writes still require record ownership/event authorization in the application layer; broad role eligibility does not grant access to every record. No client-supplied studentId is trusted. Service-to-service permissions are unresolved and receive no bypass.

## Validation and remaining gates

Run baseline/full .NET build and tests; zero build warnings/errors. Build React and check unconfigured sign-in plus health navigation in browser. Use real JWT handler tests with isolated keys; never contact a live provider in tests.

Supabase project provisioning, Google/Microsoft provider enablement, publishable URL/key values, issuer/JWKS compatibility, trusted user_role issuance, HTTPS deployment and actual browser login require later integration verification. Ownership and event access checks land with the business features. #18 remains open until these are verified. Human local review and teammate PR approval remain required; Codex execution is not evidence of Copilot Agent-mode execution.

Sources: [Supabase PKCE](https://supabase.com/docs/guides/auth/sessions/pkce-flow), [custom role claims](https://supabase.com/docs/guides/api/custom-claims-and-role-based-access-control-rbac), [Microsoft sign-in](https://supabase.com/docs/guides/auth/social-sign-in/auth-azure). User-editable user_metadata must not supply authorization roles.
