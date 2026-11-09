# Preserved Milestone 2 Feedback demonstration

This is the original issue #1 demo, preserved when the Milestone 3 layered
Feedback service replaced `src/Feedback.Api`. Its original namespaces are
retained so the existing `tests/Feedback.Api.Tests` regression suite can still
build and run without weakening assertions or dropping coverage.

The active Milestone 3 Feedback service is `src/Feedback.Api`, with separate
Domain/Data projects and `tests/Feedback.UnitTests`. This demo is not an extra
Milestone 3 service, a production fallback, or evidence that the new service
passes the historical demo's configuration contract.

The demo still requires Development plus explicit sample opt-in. Its optional
SQL implementation is preserved under `database/feedback-demo`, independently
of the newer Feedback schema. Do not apply both schemas to the same database.
The legacy PostgreSQL tests remain opt-in and do not validate the new EF repository.

Run the fictional, nonpersistent sample using
`dotnet run --project src/Feedback.Demo --launch-profile sample` (HTTP port 5196).
The optional `sample-https` profile uses port 7196 and requires a trusted local
development certificate; HTTPS was not verified during this integration.
Earlier demo instructions referring to `src/Feedback.Api` now refer to this
project instead. The sample event IDs and response contract remain unchanged.
