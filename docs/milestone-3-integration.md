# Milestone 3 branch integration — 2026-11-09

The user authorized merging all committed branch work into `Milestone3`.
The starting branch was `0710eca`, which already included Registration and
Attendance. Venue Booking (`6123f8d`, PR #5) and Event Feedback (`5320822`,
PR #6) were merged with their history preserved. The head of stacked PR #31
was already included in the starting Milestone3 branch via PR #30.
Uncommitted local editor/agent/document/history changes were left untouched.

## Integration findings and fixes

- The new layered Feedback API replaced the original demo classes, breaking
  the historical regression project. Preserved the original implementation in
  `src/Feedback.Demo` and its SQL in `database/feedback-demo`; repointed the old
  tests and added the demo to the solution. Its namespaces and sample contract
  remain intact, with separate launch ports 5196/7196. Do not apply both Feedback
  SQL schemas to the same database. The active service remains `Feedback.Api`.
- Fixed Feedback's authenticated read policy to require a recognized `user_role`,
  as required by the existing missing-role test. No test assertions were weakened.
- Replaced null JWT event handlers in two test factories with empty handlers,
  eliminating nullable warnings without changing production authentication.
- Corrected two test dependency versions from unavailable 8.3.2 to resolved 8.4.0.
- Added Vite environment typings and dependency lockfiles for Feedback.Client
  and Venues.Client so their TypeScript production builds succeed reproducibly.

## Validation of the combined tree

- `dotnet build ClubEvents.slnx`: passed, 0 warnings, 0 errors.
- `dotnet test ClubEvents.slnx --no-build`: 436 passed, 0 failed, 16 skipped.
  Skips: 4 legacy Feedback PostgreSQL tests, 6 Clubs database tests, and 6 Events
  database tests. Skips are not passes or evidence of live database correctness.
- Production builds passed for ClubEvents.Client, ClubsEvents.Client,
  Feedback.Client, and Venues.Client. ClubEvents.Client retains a bundle-size warning.
- ClubEvents.Client: 12 tests passed (5 Node and 7 Vitest).
- ClubsEvents.Client: 33 tests passed.
- Feedback.Client and Venues.Client have no automated test scripts; only builds
  were validated during integration.
- Reviewed the integration-fix diff and checked whitespace with `git diff --check`.

## Explicitly deferred

Hosted Supabase/database connectivity, database permissions, TLS/HTTPS, hosted
OAuth sign-in, and end-to-end browser workflows were not verified. Existing
peer-review and deployment gates remain applicable; merging is not a claim of
production readiness. The old Feedback demo is preserved historical scope,
not an extra service or a database-failure fallback. Earlier milestone and
fresh-session review records remain historical records, not new validation results.

## Review-process correction

This integration was pushed directly to Milestone3 at the user's request. It did not follow the assignment's required pre-merge peer-approval sequence. Dylan subsequently reported broad team security review; this is a reported team attestation, not a recorded pre-merge PR approval. See [the team review and security record](milestone-3-team-review.md) for evidence and outstanding formal signoff.
