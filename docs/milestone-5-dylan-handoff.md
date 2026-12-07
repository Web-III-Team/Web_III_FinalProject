# Dylan — ready work and remaining handoff

## All-client deployment completed — December 6, 2026

Merged PR #125 and the dependency fixes in #126 are now deployed from `44ecb0a`. All four frontends and seven APIs have ready Standard Container Apps revisions. [Current URLs and evidence](evidence/milestone-5/azure-all-clients-44ecb0a/README.md) supersede the earlier single-frontend inventory. The main app address is unchanged. Exact per-client CORS, public runtime configuration, routes and anonymous-access behavior passed smoke checks; the 161 existing database source rules still match, with no broad rule added.

Validation: backend **886 passed / 0 failed / 0 skipped** with isolated local PostgreSQL; four client suites **98 passed / 0 failed / 0 skipped**; four builds passed; **100 generated deployment checks**; **24 configuration cases in each PowerShell version**. Final live smoke **85 passed / 0 failed / 0 skipped**, plus separate host-health **15 passed / 0 failed / 0 skipped / 0 unexecuted**. These groups overlap and are not a combined count of unique tests. All four dependency audits report zero vulnerabilities. An initial smoke expectation incorrectly required authentication on the intentionally public Feedback summary; retained the initial result, corrected the target to protected feedback records and reran successfully.

Teammates still own the signed-in acceptance work below. No fresh sign-in, additional role change, rate-limit relaxation or business-data seed was performed in this redeployment. Earlier successful Profile upload/reload evidence remains historical; no new full journey is claimed. #106 stays open.

## Historical all-client deployment preparation — December 6, 2026

Branch `jaden/m5-all-clients` adds `venues-client`, `feedback-client` and `clubs-client` to the AppHost and makes
Venues, Feedback, Clubs and Events externally reachable so those clients can call them. Nothing was deployed. To put
all four clients live:

1. **Set three new AppHost parameters** (non-secret, publish mode only), next to the existing `client-origin`:

   | Parameter | Value |
   |---|---|
   | `venues-client-origin` | `https://venues-client.orangerock-10e38b5d.canadacentral.azurecontainerapps.io` |
   | `feedback-client-origin` | `https://feedback-client.orangerock-10e38b5d.canadacentral.azurecontainerapps.io` |
   | `clubs-client-origin` | `https://clubs-client.orangerock-10e38b5d.canadacentral.azurecontainerapps.io` |

   ```bash
   dotnet user-secrets set "Parameters:venues-client-origin" "https://venues-client.orangerock-10e38b5d.canadacentral.azurecontainerapps.io" --project src/AppHost
   ```

   Repeat for the other two (or let `aspire deploy` prompt for them). No new secrets: the new clients reuse
   `supabase-url` and `supabase-publishable-key`. Each value must be an exact HTTPS origin with no trailing slash
   or path. `pwsh -NoProfile -File scripts/configure-azure-secrets.ps1 -CheckOnly` now requires all three and reports
   `ready: false` until they are set and valid; running the script without `-CheckOnly` prompts for any missing
   one and strips a trailing slash.
2. **One deploy is enough.** Container App URLs are `https://<resource-name>.<environment default domain>`, and the AppHost
   reuses the existing `acaenv-m5-standard` environment, whose domain is `orangerock-10e38b5d.canadacentral.azurecontainerapps.io`
   (the live `client` URL uses it). So the origins above are known before deploying. After `dotnet aspire deploy`,
   confirm each client's actual URL matches its parameter. Only if one differs, set that parameter to the real origin
   and deploy again.
3. **Supabase Auth dashboard** (Authentication → URL Configuration → Redirect URLs). What each client needs:

   | Client | How it signs in | Supabase change |
   |---|---|---|
   | `client` (Dylan) | OAuth Server redirect to `/oauth/callback` | None (unchanged) |
   | `venues-client`, `feedback-client` (Jaden) | Email + password (`signInWithPassword`) | **None needed to sign in.** Add `https://venues-client.orangerock-10e38b5d.canadacentral.azurecontainerapps.io` and `https://feedback-client.orangerock-10e38b5d.canadacentral.azurecontainerapps.io` only so "Create account" confirmation links return to the right client (otherwise they go to the Site URL). Email sign-in must be enabled. |
   | `clubs-client` (Felipe) | Google / Microsoft OAuth (`signInWithOAuth`, redirect to the page's own URL) | **Required:** add `https://clubs-client.orangerock-10e38b5d.canadacentral.azurecontainerapps.io/` to Redirect URLs, and the Google and/or Azure providers must be enabled and configured in Supabase. If they aren't, the page loads but sign-in won't complete. |

4. **Check after deploying** (from a fresh browser): open each client URL; `GET /health` on Venues, Feedback, Clubs and
   Events returns healthy; each client's browser console shows no CORS errors; then run the signed-in journeys.
   Accounts still need a `user_role` in `app_metadata` to use role-protected pages.

The generated Azure output was checked offline with `scripts/test-azure-publish.ps1`: **100 checks passed, 0 failed,
0 live Azure checks** (all seven APIs external with their own CORS origin parameter; all four clients HTTPS, scale to
zero, Node server as a non-root user, public settings only; no secret or subscription value in the output).

After this redeploy, the "Four APIs remain internal" statement in the handoff below no longer applies: all seven
APIs have public HTTPS ingress, each restricted to its own client's origin by CORS. The generated-deployment count
below (66) predates the extended check (100).

## Current handoff — December 6, 2026

Dylan has handed the remaining deployed acceptance testing to his teammates. This section supersedes the earlier snapshots below without changing their historical results or inventing a completed review gate. All completed implementation and deployment evidence through PR #123 is pushed and merged into `feature/milestone-5-aspire-azure` (verified at `d9fa30a`). No additional feature implementation is currently planned; any defect found during the remaining tests needs a focused fix PR.

**Live app:** [Club Events](https://client.orangerock-10e38b5d.canadacentral.azurecontainerapps.io/). The frontend and seven APIs are deployed to Standard consumption Container Apps. Four APIs remain internal. All 161 exact runtime firewall rules were verified, with no allow-all Azure/Internet rule and no workstation rule. Restricted database roles and VerifyFull TLS remain required. [Real deployment evidence](evidence/milestone-5/azure/README.md) and the [chronological runbook](milestone-5-azure-deploy.md) record the successful checks, failed attempts, fixes and limitations.

Verified so far: public/internal host health, exact-origin CORS and untrusted-origin denial, missing-token rejection, seven deployed database configurations, actual SQL/TLS connections from Registration/Attendance/Profile, hosted sign-in, private picture upload/read and persistence after page reload. A fictional test image remains on the demo account. The single account Dylan identified was assigned staff at his explicit request; a fresh login is required before staff permissions can be verified. Dylan reported a possible sign-in limit; this was not independently diagnosed. Avoid repeated retries and retain provider limits.

### Teammate acceptance testing

| Check | Current status / what to record |
|---|---|
| Fresh staff sign-in and permissions | Pending. Sign in with the team's privately configured account, then verify Registration and Attendance permissions. Do not share credentials or reuse the pre-role-change token. |
| Cross-service journey | Pending. Follow [the demo script](milestone-5-dylan-demo-script.md): create/prepare a published event, registration and attendance, including an edge case. Record actual IDs, source revision and results without tokens. |
| Picture/security scenarios | Upload/read and page-reload persistence passed. Replacement, second-browser persistence, another-user denial, invalid-image/size handling and upload rate limiting remain pending on Azure. |
| Other runtime SQL checks | Per-container SQL checks in Clubs/Events/Venues/Feedback remain unexecuted. Existing health probes do not verify database readiness. |
| Evidence and final delivery | Capture actual screenshots, journey results and a fallback recording; confirm presentation coverage, rehearsal and required submission materials. Felipe's final README/architecture task remains under Jaden's plan. Confirm any required Azure DevOps submission with the instructor; GitHub use is not an instructor waiver. |

Teammates should record each test as passed, failed or unexecuted and open a focused PR for any necessary correction. Keep #106 open until its acceptance evidence is satisfied; do not close it solely because deployment is running. The assignment is not fully verified or submitted at this handoff. Preserve the documented external-review findings and review-gate exception; no later approval becomes a pre-merge approval.

Historical local validation: backend **864 passed / 0 failed / 0 skipped**; frontend **41 passed / 0 failed / 0 skipped**; configuration **12 passed** in each supported PowerShell version; generated deployment **66 passed / 0 failed**. These are previously recorded runs, not tests rerun for this documentation update or substitutes for the remaining cloud journeys. Student spending protection remains in place, but running resources can consume credit. Preserve evidence and follow the runbook's exact resource-group teardown after grading; no teardown was performed by this handoff.

## Historical status — December 5, 2026

This section supersedes the dated December 4 status below; earlier results and review history are retained.

- Dylan confirms the team **has the presentation**. Its file, slide coverage, rehearsal and Lea submission were not inspected in this check; do not treat the earlier statement that a deck must still be created as current.
- PRs #109–#116 are merged into `feature/milestone-5-aspire-azure`, checked at `31b1b77`. ServiceDefaults, picture dimensions, Contracts, configuration, upload limiting and the local AppHost are delivered. #105 is closed for local composition; #106 and #108 retain their remaining deployment/final-documentation work.
- Latest independent integration checks: **848 backend passed, 0 failed, 16 PostgreSQL skipped; 35 frontend passed, 0 failed; both builds passed**. Frontend audit after the review patch: zero reported vulnerabilities. [Review and limitations](evidence/milestone-5/apphost-review.md).

### Remaining responsibilities under Jaden's plan

| Work | Owner | What remains |
|---|---|---|
| M5-04 / #106 Azure deployment and evidence | **Dylan**; proposed reviewer Jaden | Azure hosting/ingress and production frontend wiring, real deployment, database/TLS checks, actual URLs, resource/registry evidence and teardown instructions verified against deployed resources |
| M5-06 / #108 final README and architecture | **Felipe**; reviewer Dylan | Finalize actual deployed topology, URLs and startup/teardown guidance after #106. Current local startup instructions are in the root README. |
| M5-05 / #107 configuration support | **Jaden**; reviewer Felipe | Configuration implementation is merged in #115. Coordinate real identity/storage and Azure settings as deployment requires; no new implementation is assigned by this handoff. |
| Signed-in cross-service demo and private uploads | **Dylan verifies for #106**, with the team supplying its test configuration | Execute against the actual deployed application; record source revision, result and evidence. Local health checks do not prove this journey. |
| Presentation, rehearsal and submission | **Team; each member presents their own contribution** | Presentation exists per Dylan. Confirm required coverage, actual rehearsal/fallback and submission rather than recreate it. Jaden's plan does not name one presentation owner. |

Before live deployment, the team still needs an agreed resource group/region and private Azure access; no later confirmation has been supplied here. Keep credentials outside chat/source control. Docker is unavailable in this review environment; Felipe's local dashboard/startup/persistence evidence is retained, but those checks were not independently repeated.

Use [README local startup](../README.md#milestone-5-quick-start), [configuration](configuration.md#whole-system-aspire-run), [deployment verification runbook](milestone-5-deployment-verification.md#operator-instructions) and [Dylan's demo script](milestone-5-dylan-demo-script.md). The deployment runbook is preparation, not evidence of a successful cloud deployment. GitHub versus the brief's Azure DevOps requirement still needs course confirmation if not already obtained.

## Historical snapshot — December 4

2026-12-04. Authority: Jaden's docs/milestone-5-plan.md. The discarded milestone-5-team-assignments.md filename was checked absent from Web3 and is not used. This handoff does not reassign Jaden/Felipe's work.

| Dylan task | Completed work | Remaining gate |
|---|---|---|
| M5-01 / #103 | PR #110: seven APIs reference ServiceDefaults; probes/telemetry/discovery registration/resilience, 14 standalone probe checks | Different-member review and merge; actual AppHost endpoint wiring belongs to #105 |
| M5-07 / #97 | PR #109: 2048-pixel cap with both formats/axes, inclusive success and unchanged-data HTTP rejection tests | Different-member review/merge and live deployed confirmation |
| M5-04 / #106 | PR #111: pinned local Aspire CLI, 24 offline verifier cases, operator runbook and evidence guards; combined local integration tested | Actual Azure deployment, inventory/images/URLs, protected journey/private ingress/persistence/TLS evidence, recording and teardown |
| Individual contribution | [Paragraph](milestone-5-dylan-contribution.md) uses Dylan's supplied difficulty and confirmed next-time reflection; [timed demo script](milestone-5-dylan-demo-script.md) and fictional fixtures ready | Team deck assembly/actual .pptx, Dylan rehearsal/live presentation, real fallback recording |

## Combined local verification

Merged the three exact published component heads only in a detached local checkout, not on the remote milestone branch. Combined commit 21c9818, parents b819496 (#110), 0aeb7a2 (#109), 1d70a64 (#111). Build 0 warnings/errors; **788 passed / 0 failed / 16 PostgreSQL skips**, plus **24 passed / 0 failed / 0 skipped offline verifier cases**. [Evidence and full SHAs](evidence/milestone-5/dylan-combined/README.md). These totals are a new combined result, not sums of earlier runs. No cloud checks executed.

## What must happen next

- Jaden or another different team member reviews #109/#110/#111; no submitted reviews were present when checked. Do not manufacture approval or merge under an assumed signoff.
- Jaden delivers #104 Contracts and #107 configuration. Felipe delivers #105 AppHost and #108 README/architecture. Their work was absent from milestone tip e52659e when checked; follow actual branch updates rather than this dated snapshot.
- Team agrees on one Azure resource group and region; user explicitly said they have not agreed. Configure private Azure deployment access and a supported container runtime. The Aspire CLI tooling gap is addressed in #111; the other prerequisites remain.
- Then Dylan can execute #106 and fill the actual deployment evidence. Do not create pretend URLs, screenshots, cloud output or recordings to close the task.
- Team must still deliver the .pptx and each member's experience/live segment, actual deployed fallback, reviewed milestone PR and Lea submission. Azure DevOps PR versus accepted GitHub alternative remains an explicit course decision.

## Review disposition

Local component merge was conflict-free; combined build/tests pass. No additional source fix was required. Deferred gates above are external review/team/cloud prerequisites, not passed checks. Header validation is not full image decoding; host health is not database readiness. The user supplied personal experience; no additional personal experience or completed cloud work is invented.
