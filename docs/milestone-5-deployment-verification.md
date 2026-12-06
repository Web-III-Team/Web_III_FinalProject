# M5-04 deployment verification checkpoint

## Current status — December 5, 2026

Preparation PR #111 and dependency PRs #114/#115/#116 are now merged. The local AppHost exists at milestone tip `31b1b77`; earlier statements below about missing projects or open preparation PRs are historical. See [current ownership and remaining work](milestone-5-dylan-handoff.md#current-status--december-5-2026).

**Dylan owns #106, and actual Azure deployment is still incomplete.** The AppHost currently provides local composition, not an Azure Container Apps deployment model. Add/review cloud hosting, production frontend API configuration, ingress/host/origin settings and cloud database initialization/TLS before running an actual deployment. Then collect real evidence and verify the protected journey. A deployment command or a healthy local dashboard cannot substitute for these checks.

Dylan reports the team already has its presentation; this does not establish cloud verification or rehearsal. Latest local review: backend 848 passed / 0 failed / 16 PostgreSQL skipped; frontend 35 passed; builds passed. No Azure checks executed. Prior dated results and checkpoint history below are preserved.

## Historical checkpoint — December 4

2026-12-04. Owner Dylan; proposed reviewer Jaden. Issue #106. Base e52659e. Separate branch codex/m5-deployment-verification; no AppHost/service code changes and no cloud resource creation.

Plan: add a repository-local tool manifest pinning Aspire.Cli 17.0.0; restore and verify its version/help. Add scripts/verify-azure-health.ps1 taking an operator-supplied deployment manifest with exact source SHA, client URL, and all seven APIs classified as external/internal. Validate the entire manifest before network access: only standard HTTPS Container Apps hostnames, no userinfo/query/fragment/local URL, no missing/duplicate resources, and no URL for internal services. Request external /health and /alive without credentials, disable redirects, validate minimal service/status JSON and return nonzero on failed probes. Explicitly mark internal checks unexecuted, not healthy. Record actual results only at an operator-requested output path, separate from examples.

Add deterministic offline PowerShell tests with a mocked HTTP boundary for successful checks, HTTP failure/redirect, wrong identity/status, internal-service classification and invalid manifests. Tests must never call live Azure. Provide an example manifest labelled non-deployed and operator instructions; do not create public-urls.md or deployment-output.txt as if deployment succeeded. Record AppHost #105/Contracts #104/configuration #107 and Azure location/account/container-runtime blockers. Check the real milestone branch again before claiming readiness. Commit checkpoints and open a reviewed PR; no automatic merges or invented approvals.

Official CLI source checked: https://aspire.dev/get-started/install-cli/ and https://www.nuget.org/packages/Aspire.Cli/17.0.0 . Local tool installation is supported; template installation is not CLI installation.

Status: tooling and verifier implementation complete on this branch, pending teammate review/merge. This is not completion of M5-04 deployment.

## Results and scope

- Existing root dotnet-tools.json preserved, including dotnet-ef 10.0.11; Aspire.Cli 17.0.0 added. dotnet tool restore succeeded and dotnet aspire --version returned 17.0.0. deploy/run help syntax was inspected without executing either operation. The attempt to create a manifest found the existing file and did not overwrite it.
- Verifier: public client plus all seven APIs classified in input, HTTPS Container Apps host validation, no credentials, no automatic redirects, expected API identity/status, explicit internal unexecuted results and safe result categories. Existing evidence files cannot be overwritten; use a new output filename.
- Offline PowerShell tests: **24 passed, 0 failed, 0 skipped; 0 live Azure checks executed**. See docs/evidence/milestone-5/deployment-verification. HTTP is mocked; these are script behavior tests, not deployed-system verification.
- Diff review: fixed the offline fixture's script-scope mock state (initial mocked run failed before the fixture correction). Fixed the risk of overwriting prior evidence by rejecting existing output paths, with a regression test. No new confirmed issue in the final focused diff review. No service/auth/data/UI changes and no changes to Jaden/Felipe implementation files.
- Confirmed the discarded milestone-5-team-assignments.md filename is absent from the Web3 tree. Jaden's docs/milestone-5-plan.md is still the authority.
- User confirmed the team has **not agreed on a resource group or region**. Those remain unset. No Azure login/subscription context inspected, no Docker/container runtime available on PATH, and no cloud resources created.
- Remote milestone branch remained e52659e when checked; #104 Contracts, #105 AppHost and #107 configuration were not delivered there. PR #109/#110 had no submitted reviews and remain open. Do not bypass those review/dependency gates or claim Azure readiness from a local CLI installation.

## Operator instructions

Use PowerShell 7 from the repository root. Install .NET 10, then:

```powershell
dotnet tool restore
dotnet aspire --version
pwsh -NoProfile -File scripts/test-azure-health-verifier.ps1
```

The local manifest makes Aspire available as dotnet aspire without a global install or PATH change. The existing generated .NET template package is separate. Once Felipe's AppHost is merged, Docker/other supported runtime is available, Jaden's secrets/configuration are ready and the team agrees on names/location and private Azure access:

```powershell
# Run only when src/AppHost/AppHost.csproj actually exists.
dotnet aspire run --apphost src/AppHost/AppHost.csproj
# Inspect deployment steps first; this command does not execute the deploy.
dotnet aspire deploy --apphost src/AppHost/AppHost.csproj --list-steps
# Actual deployment is a separate operator action after the prerequisites above.
```

Run the real deploy in the approved interactive context and capture sanitized output/resource/image inventory as the milestone requires. Never commit raw tokens, subscription IDs or credentials. Record the actual deployed SHA and public URLs in a new manifest file outside source control. The example file is deliberately exampleOnly=true and contains placeholders: the verifier refuses it.

```powershell
pwsh -NoProfile -File scripts/verify-azure-health.ps1 `
  -ManifestPath C:/private/deployed-manifest.json `
  -OutputPath docs/evidence/milestone-5/azure-health-ACTUAL-TIMESTAMP.json
```

Fill in actual values and remove the example marker only for an actual deployment. All seven service names must be present exactly once. Set non-public services to ingress=internal with no baseUrl; do not make them public just to pass this script. Only standard HTTPS *.azurecontainerapps.io root URLs are supported by this verifier. Custom domains require a separately reviewed policy update. Output includes sourceRevision/time and separates passed/failed/skipped/unexecuted. A failed HTTP/body check throws (nonzero exit under pwsh -File); invalid inputs fail before network calls and produce no new result file. Never reuse an older result file as evidence for a failed invocation.

The script tests public host health only. Internal health, private ingress isolation, sign-in, cross-service behavior, database readiness, persistent images, registry/resource inventory and teardown still need separate real operator evidence. Public 200 responses do not prove the whole deployment is ready or the protected journey works.

## Publication

PR #111: https://github.com/Web-III-Team/Web_III_FinalProject/pull/111 . Targets feature/milestone-5-aspire-azure, not merged; different-member review pending. Planning checkpoint c3042e2 and implementation checkpoint 3422e27 are retained. #106 remains open for actual Azure deployment/evidence.

## Dylan completion handoff

See [ready work and remaining handoff](milestone-5-dylan-handoff.md), [combined local evidence](evidence/milestone-5/dylan-combined/README.md), [individual contribution](milestone-5-dylan-contribution.md) and [demo segment](milestone-5-dylan-demo-script.md). Combined code checks passed; real Azure deployment and presentation execution remain pending. No remote PR was merged by this handoff checkpoint.
