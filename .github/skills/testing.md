# Testing Skill

When asked to write or update tests, follow the R-PIV validate phase:

## Before writing tests
1. Run `dotnet build` and confirm it passes. Fix build errors first.
2. Run `dotnet test` and record the baseline (passing / failing / skipped counts).

## Test structure
- **Unit tests** (`*.UnitTests/`): Test domain entities, business rules, and application services in isolation using mocks/fakes for repositories.
- **Integration tests** (`*.IntegrationTests/`): Test API endpoints end-to-end using `WebApplicationFactory<Program>` with an in-memory or test-double repository.

## Required coverage per service
1. Domain rules: all invariants, edge cases, and rejection conditions.
2. Repository: happy path, duplicate detection, conflict detection (using in-memory implementation).
3. Application service: valid input, invalid input, unavailable dependency (mock returning failure).
4. API endpoints: 200/201 happy path, 400 bad input, 404 not found, 409 conflict, 503 dependency down.
5. Authentication & authorization:
   - No token → 401 Unauthorized
   - Invalid/expired/wrong-issuer/wrong-audience/untrusted-key token → 401 Unauthorized
   - Valid token, wrong scope → 403 Forbidden
   - Valid token, correct scope → expected success response
   - Public endpoint → 200 without token
   - Browser sign-out coverage → Open a protected page while signed in, complete logout through the app, and verify the same browser session must sign in again to reopen the page. If independent sessions are supported, verify the other session stays signed in.

6. Object ownership: independently authenticated other-user read and replacement are denied; re-read as the owner to confirm unchanged data. Include resource-state transitions where they change access.
7. Uploads: MIME/signature, empty/malformed input, byte and documented dimension/pixel limits, and documented rate limits. Verify successful upload and unchanged profile/image after each rejection. Report absent required controls or missing tests as findings; do not invent passing coverage.

## Test naming convention
`MethodOrEndpoint_Scenario_ExpectedResult`
Example: `TryReserveAsync_OverlappingBooking_ReturnsOverlap`

## After writing tests
1. Run `dotnet test` and confirm all new tests pass.
2. Report passed, failed, skipped and unexecuted separately. Name the actual missing dependency (for example PostgreSQL); skipped checks are never passes.
3. Confirm no secrets or real credentials appear in test files.
