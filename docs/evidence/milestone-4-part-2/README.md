# McGill review evidence — 2026-11-30

Target main SHA: 8e1649a4d21795f3473fe97d766ee898f6334e46. Isolated detached clone; reviewed source unchanged.

- mcgill-build-output.txt: dotnet build McGillPortal_ProjWeb3.slnx --no-incremental --no-restore; exit 1, CS0117, zero warnings/one error.
- mcgill-test-output.txt: dotnet test McGillPortal_ProjWeb3.slnx --no-restore --logger "trx;LogFilePrefix=mcgill" --results-directory <this directory>; overall exit 1. Three TRX files record 660 unit, 440 integration, 308 client passes; no failures/skips. Contract assembly unexecuted.
- test-summary.json: totals parsed from TRX counters; compilation blockers are separate from test failures.
- mcgill-authorization-probes.txt: independently authored diagnostic source in tools/milestone-4-review. Existing real API test host/JWT handler, EF InMemory and disposable signed tokens; no live credentials. Three reported security expectations fail (diagnostic exit zero is not a passing security result).
- mcgill-startup-output.txt: API migrations/fictional Development seed and startup against dedicated LocalDB, never default development database.
- startup-and-tracker-summary.txt: manual startup target error, Docker blocker, API status codes and unauthenticated read-only tracker-search response.

Raw build/test logs include machine paths, test names and fictional fixture output; no bearer tokens or private credentials intentionally logged. Current runtime live checks do not verify production TLS or real Keycloak sessions. See the review record for precise limits and human gates.

Startup-log trailing whitespace was normalized for repository checks; command output content is otherwise preserved.
