# Feedback summary implementation plan

For [issue #1](https://github.com/Web-III-Team/Web_III_FinalProject/issues/1). The user approved a scope revision on 2026-10-08: deliver one development-only sample-data summary endpoint to demonstrate the AI-assisted workflow. This does not complete Milestone 1. The fresh-session review and original checkpoint history below are preserved.

Implemented: summary models/service/read interface, deterministic sample repository, HTTP endpoint, Swagger, Development-environment plus explicit-opt-in startup guard, and unit/HTTP/configuration tests. Existing PostgreSQL code, schema/seed scripts, and opt-in tests are preserved. Live Supabase integration, database permissions verification, database TLS verification, and database-unavailable HTTP behavior are explicitly deferred. No sample fallback for database failures is permitted. The user authorized the PR/review checkpoint after receiving endpoint results. Review results are recorded in feedback-summary-review.md; the reflection now includes the user's perspective. PR #2 is open and remains unmerged.

## Approved scope revision — 2026-10-08

The human chose to reduce the original PostgreSQL scope to keep the assignment focused on the AI-assisted workflow. This is a scope revision following the completed fresh-session review, not a claim that another fresh-session review occurred. Triage checked the live issue and all repository issues/PRs: only issue #1, zero open or closed PRs, and no related/conflicting issue or PR found. Baseline was reverified: build 0 warnings/errors; 17 passed, 4 skipped database tests, 0 failed.

The user approved the revised issue description and ordered checkpoint plan, authorized updating GitHub and local documents, and authorized only the sample repository implementation now. The existing PostgreSQL work must remain intact. Current work order supersedes the historical work order below:

1. **Scope documents:** update issue #1 and its local draft, this plan, README, and the design status; label database work as deferred while retaining the review history.
2. **Sample repository:** add `src/Feedback.Api/Infrastructure/DevelopmentFeedbackRepository.cs` with fixed fictional data and event filtering. Add `tests/Feedback.Api.Tests/DevelopmentFeedbackRepositoryTests.cs` covering determinism, event isolation, empty results, summary counts/averages, and cancellation. Reuse the existing models/interface/service. Build/test and stop for review.
3. **Endpoint (implemented, awaiting checkpoint review):** update `Program.cs`, project dependencies, appsettings/launch settings; register samples only in Development with explicit opt-in, fail clearly otherwise, validate UUIDs, add the route and Swagger. Add HTTP/configuration tests for valid/empty/invalid IDs and registration guards. No database wiring or automatic fallback. Update startup instructions, build/test/smoke-test, and stop for review.
4. **PR and reflection (later checkpoint):** open a PR describing actual scope/results/limitations; review its diff and record findings as fixed or deferred in `docs/feedback-summary-review.md`. Draft `docs/feedback-summary-reflection.md` from actual events, including the oversized initial scope and human scope reduction, and ask for the user's perspective before completing it.

## Fresh-session review and approval — 2026-10-08

Independently reviewed the live GitHub issue, milestone design, issue draft, implementation plan, and existing API/test projects in a fresh session. Confirmed that only project setup existed at review time. The user approved the revised plan, with the requirement to distinguish implemented Feedback functionality from the remaining planned services and never imply that all of Milestone 1 is implemented.

Initial authorized checkpoint: summary logic, response/domain models, the repository read interface, and unit tests, followed by review. The user subsequently authorized the database checkpoint only: inspect available setup, implement the PostgreSQL repository/schema/separate seed, add isolated integration tests, build and rerun tests, record unavailable checks, then stop before the HTTP endpoint.

Review adjustments: specify concrete files; test average tolerance and all five string keys; arrange isolated PostgreSQL storage before integration tests; enforce table constraints and schema-restricted access; validate TLS; seed explicitly, never on startup; parse malformed UUIDs into the required 400 body; map connection failures to the required safe 503 body without masking unrelated defects.

## Original work order — historical, superseded by the scope revision

1. **Set up the project.** Create a .NET 10 solution, the API in `src/Feedback.Api`, and tests in `tests/Feedback.Api.Tests`. Add `global.json` and `.gitignore`. Check that the solution builds.

2. **Calculate the summary.** Add `src/Feedback.Api/Contracts/FeedbackSummaryResponse.cs`, `Domain/FeedbackSubmission.cs`, `Application/FeedbackSummaryService.cs`, and `Repositories/IFeedbackRepository.cs` (the latter three also under `src/Feedback.Api`). Use only `ListForEventAsync`; defer write operations. Add `tests/Feedback.Api.Tests/FeedbackSummaryServiceTests.cs`. Test empty feedback, repeated ratings, each rating, all five keys, nonnegative counts, count totals, and unrounded averages with numeric tolerance. Also verify response serialization and forwarding of the requested event ID and cancellation token. An empty result has a null average and five zero counts. The test stub is not a production storage fallback.

3. **Connect the database.** Add the PostgreSQL repository in `Infrastructure` and schema/sample-data scripts in `database/feedback`. Read only the requested event’s feedback. Keep credentials out of source control and validate TLS certificates. Test with an isolated database, including records from different events.

4. **Expose the endpoint.** Configure `Program.cs`, app settings, and launch settings for HTTPS on port 5106. Add Swagger and the summary route. Test valid requests, invalid IDs (400), and unavailable storage (503). Confirm the API starts without the other services.

5. **Validate and document.** Run the build and tests, then try the endpoint with seeded PostgreSQL data. Update `README.md` with setup instructions and `milestone-1-design.md` with the response format. Record any checks we couldn’t run.

6. **Open and review the PR.** Link it to issue #1. Record review findings and whether each was fixed or deferred in `docs/feedback-summary-review.md`, then write a short reflection in `docs/feedback-summary-reflection.md`.

We’ll check in after each step so you can review the progress.

.NET 10 is installed, but we still need a dedicated PostgreSQL test connection. No duplicate issues or PRs were found before issue #1 was created. The original plan has now received the fresh-session review and user approval recorded above.

## Checkpoint 2 verification

Verified on 2026-10-08: `dotnet build ClubEvents.slnx --no-restore` succeeded with zero warnings and zero errors. `dotnet test ClubEvents.slnx --no-build --no-restore` passed all 12 tests, with zero failures and zero skipped tests. PostgreSQL and HTTP verification are deferred until those implementations exist. Checkpoint 2 is complete; stop for user review before database integration.

## Checkpoint 3 — database implementation

Added `Infrastructure/PostgresFeedbackRepository.cs` and `FeedbackDataSource.cs` under the API, using Npgsql 10.0.3. Reads use a UUID parameter and the qualified `feedback.submission` table. The factory requires VerifyFull TLS and disables sensitive diagnostics; API wiring remains deferred.

Added `database/feedback/schema.sql`, `seed.sql`, and `README.md`: repeatable owner-run setup, required constraints, event-ID index, Feedback-only reader grants, explicit fictional development seed, and credential/TLS/test setup instructions. No API startup migration or seeding was added. Tests copy the SQL setup script to their output directory.

Added `FeedbackDataSourceTests.cs` and `PostgresFeedbackRepositoryTests.cs` under the test project. Integration tests require separate owner/reader connections to the same dedicated `feedback_test` or `feedback_test_*` database, verify the actual database before writing, and clean up only random event rows. Missing connections are reported as skips. A configured but failing database is a test failure, not a skip.

Setup inspection found no PostgreSQL service, psql/Docker command, or relevant connection environment variables; the API has no UserSecretsId. No database credentials were read or printed. Configure the two local test connection variables and trusted TLS certificates as documented in `database/feedback/README.md`; never paste credentials into chat.

Verification on 2026-10-08:

- `dotnet restore ClubEvents.slnx` succeeded after allowing access to the local NuGet configuration; Npgsql 10.0.3 is pinned in the API project.
- `dotnet build ClubEvents.slnx --no-restore` succeeded with **0 warnings and 0 errors**.
- `dotnet test ClubEvents.slnx --no-build --no-restore` reported **17 passed, 0 failed, 4 skipped** (21 total). All 12 existing summary tests and 5 new connection-security unit cases passed. These unit checks validate configuration, not a real TLS handshake.
- The four PostgreSQL tests were explicitly skipped because the isolated test connections are absent. Live SQL execution, persisted reads, permission enforcement, schema repeatability, and actual TLS handshakes remain **unexecuted**, not passed. The separate development seed was not executed either.
- `Program.cs` remains the empty API bootstrap: no endpoint, database registration, automatic schema setup, or seeding was added.

Database checkpoint implementation is ready for review with live verification pending. Stop here before implementing the HTTP endpoint.

## Revised checkpoint — sample repository

Added the deterministic fictional sample repository and repository/service tests. The two event IDs and expected summaries are documented in README. `Program.cs` is unchanged; no endpoint, repository registration, environment guard, or database fallback is implemented in this checkpoint. Database source, SQL scripts, and integration tests remain unchanged.

Verification on 2026-10-08: GitHub issue #1's revised title and body were saved and checked in the browser; the local issue draft mirrors the approved scope and review history. `dotnet build ClubEvents.slnx --no-restore` succeeded with **0 warnings and 0 errors**. `dotnet test ClubEvents.slnx --no-build --no-restore` reported **22 passed, 0 failed, 4 skipped** (26 total): the previous 17 tests plus 5 sample-repository tests passed. The 4 PostgreSQL integration tests remain skipped for missing isolated connections; live database permissions and TLS checks are deferred, not passed. HTTP behavior, invalid-ID responses, and the Development/opt-in guard remain unimplemented and untested until the next checkpoint.

Sample repository checkpoint complete. Stop for user review before implementing the HTTP endpoint.

## Revised checkpoint — endpoint and Swagger

The user authorized this checkpoint after reviewing the sample repository, with a stop before opening a PR. Added the summary GET route and Swagger in `Program.cs`, `Contracts/ApiErrorResponse.cs`, Swashbuckle dependencies, and explicit `sample`/`sample-https` launch profiles. `Feedback:UseSampleData` defaults to false; startup requires both Development and an explicitly true setting, otherwise it fails clearly. There is no database registration, connection attempt, or fallback. PostgreSQL implementation and SQL/test files remain intact.

Added `FeedbackEndpointTests.cs` with 14 HTTP/configuration cases: both sample events, exact response fields/counts and average tolerance, unknown event, malformed/all-zero IDs with exact error fields and no repository read, missing/false/malformed sample-mode flags, Production/Staging rejection, Swagger UI/OpenAPI, and a simulated repository exception that must not yield a successful sample response. Existing summary tests still cover all individual rating values. The simulated failure check does not claim real database-unavailable behavior is verified.

Verification on 2026-10-08:

- **Build passed:** `dotnet build ClubEvents.slnx --no-restore`, 0 warnings/errors.
- **Final tests passed:** `dotnet test ClubEvents.slnx --no-build --no-restore`, 36 passed, 0 failed, 4 skipped (40 total).
- **Initial environment failures:** the sandboxed test run had 28 passed, 8 failed, 4 skipped because the HTTP host could not write the Windows .NET event log. The identical tests passed outside the sandbox after permission was granted. Restore and local server startup likewise needed access outside the sandbox. No test assertions were weakened.
- **Live HTTP smoke tests passed:** explicit `sample` profile on localhost:5106; two sample-event summaries and an unknown event returned expected 200 JSON, malformed/all-zero UUIDs returned exact 400 error JSON, Swagger JSON returned 200. Swagger UI rendered with the fictional/nonpersistent notice; browser Try it out returned the first event's count 3, average 13/3, and counts 0,0,1,0,2. The temporary server was stopped afterward.
- **Skipped:** 4 PostgreSQL integration tests, due to missing isolated connections; these are not passed checks.
- **Unexecuted/deferred:** real database integration, permissions, TLS and SQL seed verification, database-unavailable HTTP mapping; local HTTPS smoke testing (no valid development certificate found). Optional HTTPS setup is documented without claiming verification.

README contains launch commands, sample IDs/results, exact error behavior, and the limitations. The full-Milestone design remains future scope. Stop for user review before creating the PR, recording its diff review, or drafting the reflection.
