# All-client Azure redeployment — December 6, 2026

Actual deployed source: **44ecb0a18f762301ebc0285fc074e868a0fddb14** (merged PR #125 plus validated dependency fixes in #126). `dotnet aspire deploy` completed with exit 0. All eleven resources have ready revisions in the existing Standard consumption environment, rg-webiii-m5, Canada Central. Student spending protection was verified; this is not a guarantee of zero credit usage.

| Frontend | HTTPS URL |
|---|---|
| Registration, Attendance & Profile | https://client.orangerock-10e38b5d.canadacentral.azurecontainerapps.io/ |
| Clubs & Events | https://clubs-client.orangerock-10e38b5d.canadacentral.azurecontainerapps.io/ |
| Venues | https://venues-client.orangerock-10e38b5d.canadacentral.azurecontainerapps.io/ |
| Feedback | https://feedback-client.orangerock-10e38b5d.canadacentral.azurecontainerapps.io/ |

This supersedes the older single-frontend/four-internal-API inventory. All seven APIs are public over HTTPS for their clients. Protected operations still require validated tokens and their role/ownership policies; the Feedback summary remains intentionally public. Existing databases, restricted roles, VerifyFull TLS, private pictures and the 161 exact database source rules were preserved.

Evidence files:

- deployment-manifest.json: actual four client URLs, seven API URLs and source revision.
- apps.json: sanitized live state, ready revisions, HTTPS settings and deployed image references for all eleven apps.
- registry.json: eleven real image repositories.
- live-smoke.json: **85 passed / 0 failed / 0 skipped**, covering deployment readiness, four built bundles/runtime configs/private-file denial, direct SPA routes, seven exact CORS origins/untrusted-origin denial/protected-record 401 checks, public Feedback empty summary and invalid-ID contracts.
- public-health.json: **15 passed / 0 failed / 0 skipped / 0 unexecuted**; a separate overlapping host-health check, not an additional fifteen unique business tests.
- live-smoke-initial.json: retained initial **81 passed / 1 failed**. The test incorrectly expected a 401 from the contractually public Feedback summary. Corrected the smoke target to protected feedback records; no authentication policy was changed. The initial failure is not relabeled as passed.
- firewall-check.json: 161 outbound addresses match 161 existing exact-source rules, zero broad allow rules, no rule changes for this redeployment.
- local-validation.json: local build/test/configuration/audit results; not cloud business-journey results.
- deployment-output.txt: sanitized command/result summary. Raw logs remain private and ignored.

The new dependency audit findings were fixed before deployment: a compatible Clubs WebSocket patch, and React Router DOM 7.18.7 in Venues/Feedback because the affected v6 line had no current fix. Tests and builds passed after updating; actual signed-in routing remains teammate acceptance work. No credentials, account identifiers, actual firewall addresses or private image URLs are included.

Unexecuted here: signed-in cross-service CRUD, renewed staff-token acceptance, picture replacement/second-browser persistence, ownership/rate-limit scenarios, remaining per-container SQL probes and final presentation/submission checks. Keep #106 open; these are assigned to teammates per Dylan. See [the runbook](../../../milestone-5-azure-deploy.md) and [handoff](../../../milestone-5-dylan-handoff.md). Teardown remains required after grading; it was not executed.
