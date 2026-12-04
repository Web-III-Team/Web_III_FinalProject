# Milestone 5 — Dylan checkpoints

2026-12-04. Follow Jaden's docs/milestone-5-plan.md; the conflicting earlier assignment is not used. Milestone branch e52659e already contains PR #101 via #102. Work branch codex/m5-dylan-foundation; every checkpoint is committed and goes through a different-member PR review before merge.

## Published assignments

| Item | Owner | Proposed reviewer | Issue | Dependencies |
|---|---|---|---|---|
| M5-01 ServiceDefaults | Dylan | Jaden | #103 | Ready after #101/#102 |
| M5-02 Contracts | Jaden | Felipe | #104 | Parallel with M5-01 |
| M5-03 AppHost/discovery | Felipe | Dylan | #105 | #103/#104 |
| M5-04 Azure deployment/evidence | Dylan | Jaden | #106 | #105/#107, Azure access and agreed resource group/region |
| M5-05 configuration/secrets | Jaden | Felipe | #107 | Coordinate AppHost/Azure |
| M5-06 README/architecture | Felipe | Dylan | #108 | AppHost and real deployment evidence |
| M5-07 picture dimension cap | Dylan | Jaden | #97 | Independent checkpoint |
| M5-08 upload throttling | Jaden | Felipe | #98 | Coordinate shared Profile rule/threat files |

Reviewer routing is proposed coordination, not approval. Every member still prepares/presents their own contribution and demo segment. The plan is published on the milestone branch already; do not recreate the discarded split. GitHub is the actual tracker; Azure DevOps PR/course platform acceptance remains an explicit submission question.

## Checkpoint 1 — M5-01 implementation plan

- Generate src/ServiceDefaults using Aspire.ProjectTemplates@17.0.0, net10.0; reference it from all seven API projects and add it to ClubEvents.slnx. Do not install the obsolete Aspire workload.
- Add shared telemetry, service discovery, health and resilience. Preserve existing health JSON contract (service/status), expose anonymous minimal /health and /alive in all environments for Azure probes, and remove competing health registrations. Health initially checks the host itself only: it does not prove database/dependency readiness.
- AddServiceDefaults after builder creation and MapDefaultEndpoints after app creation in each API. Do not change Domain/Data dependencies or other services' routing/ownership policies.
- Preserve the current single-attempt downstream behavior: disable automatic retries until idempotency is agreed, while retaining timeout/circuit-breaker protections. A repeated storage write is unsafe. Do not claim AppHost or interservice logical-URI wiring is implemented by registering discovery alone; Felipe owns that checkpoint.
- Add shared-health tests for anonymous probes with fallback auth and non-development hosting, failure sanitization/readiness-vs-liveness, and run the whole existing suite. Start all seven API projects standalone and query both probes with no live secrets/database calls; record exact limits.
- Files: src/ServiceDefaults, seven Api csproj/Program.cs, ClubEvents.slnx, focused shared tests and checkpoint evidence/docs. Existing health response tests should continue to pass.

## Checkpoint 2 — M5-07 implementation plan

- Define maximum width/height 2048 pixels in ProfileImageRules (at most 4,194,304 declared pixels). Keep the existing 2 MB limit and JPEG/PNG checks. Reject excessive dimensions in the domain validator before application storage access, using existing invalid_image/400 contract; do not add a decoder or new storage path.
- Unit boundaries: PNG/JPEG at 2048 accepted; width/height 2049 rejected; keep zero/malformed/truncation/size coverage.
- HTTP tests: both formats at boundary can be read by a second authenticated client for the same owner; excessive width/height returns 400 and preserves old profile response, object keys and bytes. No live provider/browser claim from these tests.
- Files: ProfileImageRules.cs, ProfileImageValidator.cs, existing validator and endpoint test classes, threat-model dimension rows and this record. Leave #98 rate policy for Jaden.

## Checkpoint 3 — Azure readiness

Do not deploy until Felipe's AppHost and Jaden's configuration are ready and the resource names, group, region and authenticated subscription are established. No Aspire CLI, Azure CLI/azd or Docker was found on PATH in the initial inspection. No AppHost exists at the baseline. Prepare operator instructions and record blockers; never invent cloud URLs, registry screenshots, healthy dashboard or deployment success.

## Reference and technical adjustments

Official ServiceDefaults documentation: https://learn.microsoft.com/dotnet/aspire/fundamentals/service-defaults . The generated template maps probes in Development only and uses default retry behavior; the above explicit customizations address the assignment's deployed health checks and existing non-idempotent HTTP calls. Template package installed as version 17.0.0; subsequent creation should use --no-update-check to avoid unnecessary global template-cache writes. No production credentials inspected or printed.

## Results

M5-01 implemented in this branch; build 0 warnings/errors, final suite 776 passed / 0 failed / 16 PostgreSQL skips. Shared probes add 7 cases. Standalone check results are in docs/evidence/milestone-5/service-defaults/standalone/results.json. Earlier compatibility regressions and the probe-fixture correction were fixed before the final full run; see evidence README. Different-member review/merge pending.

M5-07 implemented and validated separately on codex/m5-profile-dimensions to keep reviews independent: full suite 781 passed / 0 failed / 16 skips, including 12 new PNG/JPEG boundary/preservation cases. Its own PR/commit evidence is separate; these two totals are not a claim of a combined-tip run.

M5-04 remains blocked by AppHost/configuration/tooling and deployment-context/location prerequisites. See docs/milestone-5-azure-readiness.md. No cloud output or screenshots fabricated. The presentation/deployed demo and Azure DevOps/GitHub acceptance gates remain team work.

## Diff review disposition

Fixed during validation: initial shared health registration changed GET-only behavior and Swagger discovery; replaced it with GET routes backed by HealthCheckService, retaining anonymous metadata and the original JSON. Fixed: separated method-only test assertions from a fallback-auth fixture without an authentication handler. Fixed in operator script: use configured localhost host instead of weakening AllowedHosts. Deferred: real OTLP collector export, AppHost/logical service discovery journey, dependency readiness and Azure rollout require #105/#107/#106 and were not certified here. Final diff inspected for layer boundaries, duplicate routes, retry side effects and secret exposure; independent teammate review is still required.

Verified standalone Development checks: 14/14 (health and alive on seven independently started services). All test processes stopped. A self-check success does not establish database connectivity or application readiness.

## Published review checkpoints

ServiceDefaults: PR #110 (https://github.com/Web-III-Team/Web_III_FinalProject/pull/110), implementation 99f5080. Dimension rule: independent PR #109 (https://github.com/Web-III-Team/Web_III_FinalProject/pull/109), implementation 8a5caca. Both target feature/milestone-5-aspire-azure and await a different team member's review; neither was merged by the agent. Published GitHub diffs were fetched for the review pass. Azure task #106 remains open with its blockers recorded.
