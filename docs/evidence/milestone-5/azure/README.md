# Azure deployment evidence — December 6, 2026

Source: bb85eb1d0bae8500e8449e3d827d3dabdaff2050. Target: rg-webiii-m5, Canada Central, explicit Standard consumption environment. All eight application resources deployed successfully. This is real deployment evidence, not the example manifest.

- deployment-manifest.json: actual public URLs and intended internal/public service boundary.
- resources.json and registry.json: sanitized actual resource/repository inventory; no account IDs, credentials, financial balances or workstation addresses.
- public-https-checks.json: first successful public run; public-https-final.json: later successful run after origin correction. Each has 7 passed, 0 failed, 0 skipped, 4 internal checks unexecuted by that public-only tool.
- internal-health-checks.json: four later successful HTTPS health requests from the deployed client container, recorded from real console output; no database readiness claim.
- cors-checks.json: all three public APIs allow the exact final frontend origin.
- access-checks.json: missing-token 401 and untrusted-origin denial checks passed for Registration, Attendance and Profile.

Failed provisioning attempts are described in [the deployment runbook](../../../milestone-5-azure-deploy.md). Raw local deployment logs are ignored because they can contain account identifiers; this folder contains only sanitized results. No signed-in journey, cloud database CRUD, upload/download, screenshots or teammate approval is fabricated. Runtime database firewall access is awaiting Dylan's explicit decision on the 161 reported shared outbound addresses. Keep the deployment issue open.

## Runtime connectivity continuation

See runtime-firewall-check.json for the exact-address set comparison when rollout completes, deployed-db-configuration-checks.json for seven safe configuration comparisons, and runtime-sql-checks.json for the three real container-to-database TLS/log-in checks. This supersedes the earlier pending-firewall-decision status above. Signed-in HTTP workflows, picture persistence and four other runtime SQL checks remain unexecuted; no human approval or browser journey is invented.

Signed-in continuation: signed-in-profile-checks.json records actual hosted sign-in, private picture upload/read and persistence after reload. The requested single-account staff role is configured, but a fresh login and the full cross-service journey remain pending.
