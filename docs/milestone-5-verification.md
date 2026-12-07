# Milestone 5 — Test and CI results

One page per assignment check, each linked to its evidence. Results are from the
deployed source `44ecb0a` unless stated otherwise.

## Current submission checks — December 7

Deployed source **7f5ee76** includes the contribution updates and #130 email/password sign-in. [All five CI jobs passed](https://github.com/Web-III-Team/Web_III_FinalProject/actions/runs/47757610147). The updated Clubs client passed **45 local tests, 0 failed**, and its build passed. Real redeployment exited 0; **85 live smoke checks** and separate overlapping **15 host-health checks** passed with zero failures/skips. All eleven revisions are ready. [Current evidence](evidence/milestone-5/azure-submission-7f5ee76/README.md). Earlier local results below remain dated at their original source; the backend suite was not redundantly rerun locally for documentation and frontend-only changes.

Dylan reports the team completed the Azure cross-service rehearsal. This is recorded as team confirmation, separate from automated/live checks observed here. Presentation and supporting files remain external by instruction; actual Lea upload is not verified here.

## Commands

| Step | Command (from the repository root) |
|---|---|
| Build | `dotnet build ClubEvents.slnx` |
| Test | `dotnet test ClubEvents.slnx` |
| Client tests and build | `npm ci && npm test && npm run build` in each `src/*.Client` folder |
| Run locally | `cd src/AppHost` then `aspire run` |
| Run one service alone | `dotnet run --project src/Clubs.Api --launch-profile http`, then open `http://localhost:5101/health` |
| Check deployment settings | `pwsh -NoProfile -File scripts/configure-azure-secrets.ps1 -CheckOnly` |
| Deploy | `dotnet tool restore` then `dotnet aspire deploy` from `src/AppHost` |
| Tear down | `az group delete --name rg-webiii-m5` |

The deployment uses `aspire deploy` rather than `azd up`: it is the assignment's
default, and the AppHost already describes every resource, so no separate `azd`
project was needed.

## Historical results at the earlier deployed source

| Check | Result | Evidence |
|---|---|---|
| CI pipeline | GitHub Actions runs on every pull request: restore, build and test of `ClubEvents.slnx`, plus `npm ci`, `npm test` and `npm run build` for all four clients. Failures show on the PR. First run (PR #128): **all 5 jobs passed**. Build 0 warnings, 0 errors; 886 tests across 18 test projects, 870 passed, 0 failed, 16 skipped (the database tests, since CI has no database); all four clients tested and built. | [`.github/workflows/ci.yml`](../.github/workflows/ci.yml), [CI run](https://github.com/Web-III-Team/Web_III_FinalProject/actions/runs/47745907884) |
| Build | 0 warnings, 0 errors | [local validation](evidence/milestone-5/azure-all-clients-44ecb0a/local-validation.json) |
| Backend tests | 886 passed, 0 failed, 0 skipped (with a local PostgreSQL, so the 16 database tests ran too). In CI, without a database, those 16 skip. | [local validation](evidence/milestone-5/azure-all-clients-44ecb0a/local-validation.json) |
| Client tests | 98 passed, 0 failed across the four clients; all four production builds pass; 0 dependency vulnerabilities | [local validation](evidence/milestone-5/azure-all-clients-44ecb0a/local-validation.json) |
| Deployment settings check | 24 cases passed in both PowerShell 7 and Windows PowerShell 5.1 | [local validation](evidence/milestone-5/azure-all-clients-44ecb0a/local-validation.json) |
| Generated Azure output | 100 checks passed (ingress, scaling, CORS, HTTPS URLs, no secrets), checked without deploying | `scripts/test-azure-publish.ps1` |
| Independent services | All seven APIs started on their own with `dotnet run`; 14 of 14 `/health` and `/alive` checks returned healthy | [ServiceDefaults evidence](evidence/milestone-5/service-defaults/README.md) |
| Local composition | `aspire run` started every resource healthy; each service's database got its schema; data survived a restart; Clubs also ran standalone | [AppHost validation](evidence/milestone-5/apphost-local.md), [dashboard screenshot](evidence/m5-aspire-dashboard.png) |
| Containers | Eleven images built and pushed to the Azure Container Registry | [registry](evidence/milestone-5/azure-all-clients-44ecb0a/registry.json) |
| Azure deployment | `aspire deploy` exit 0; all eleven Container Apps have ready revisions | [deployment output](evidence/milestone-5/azure-all-clients-44ecb0a/deployment-output.txt), [apps](evidence/milestone-5/azure-all-clients-44ecb0a/apps.json) |
| Post-deployment smoke check | 85 passed, 0 failed: the four clients, their runtime settings, page routes, each API's CORS (allowed and untrusted origins), and 401 without sign-in | [live smoke](evidence/milestone-5/azure-all-clients-44ecb0a/live-smoke.json) |
| Azure health | 15 of 15 public health checks passed over HTTPS | [public health](evidence/milestone-5/azure-all-clients-44ecb0a/public-health.json) |
| Database access | Each API's connection settings verified; real TLS connections confirmed from Registration, Attendance and Profile | [database checks](evidence/milestone-5/azure/runtime-sql-checks.json) |
| Configuration | No secret, connection string or subscription ID committed; `tests/Configuration.Tests` fails the build if one is | [configuration guide](configuration.md) |

## Not automated, or still to run by hand

- **Signed-in journeys on Azure.** Each member signs in to their own client and runs
  their segment of [the demo script](milestone-5-demo-script.md). The automated checks
  above cover the deployment and anonymous access, not signed-in business actions.
  Record each result in the demo script.
- **The initial smoke run had 1 failure** (81 passed): the test wrongly expected the
  public Feedback summary to require sign-in. The test was corrected; the app was not
  changed. The original result is kept in
  [live-smoke-initial.json](evidence/milestone-5/azure-all-clients-44ecb0a/live-smoke-initial.json).
- **Database tests in CI** skip, because CI has no database; they run locally against
  PostgreSQL.
- **The automated tests never call Azure.** The smoke and health checks above are
  separate scripts run against the live deployment.
