# Milestone 4 Part 2 â€” Dylan's McGill review

Review date: 2026-11-30 (America/Toronto). Technical review complete; Dylan confirmed all four findings on 2026-11-30. Owning-team tracker work, PR review and course submission remain pending.

## Target and provenance

- Reviewing team: Web-III-Team. Reviewing member: Dylan. AI assistance: Codex coordinator and a read-only Code Review subagent, invoked as required by the Project Review procedure.
- Reviewed team: McGillPortal. Repository: https://dev.azure.com/WebProg3Project/McGillPortal/_git/McGillPortal_Project
- Local source: C:/Users/dylan/Web3/McGillPortal_Project.
- Reviewed integration branch: main, exact SHA `8e1649a4d21795f3473fe97d766ee898f6334e46` (merged PR 27). No feature/milestone-4-security branch in supplied refs. origin/Milestone4 at `3dfbdec6a5ca1321b5d2b09fdc643b946fc07e60` is an ancestor; main contains the merged milestone and subsequent event changes.
- Testing: separate detached clone at the same SHA; no tracked files changed in either external checkout, no external commits, pushes, patches or PRs. Independently authored probes use the existing test host from outside their checkout.
- Original branch base: Milestone3 at `42282c4`; current PR target: feature/milestone-4-security, per Dylan's 2026-11-30 request. Our branch: feature/milestone-4-part-2-review; keep it after merge. Preserved Jaden's separately authored [Missing Piece review](milestone-4-part2-review.md), which arrived remotely while this work was underway. McGill and The Missing Piece are different targets. Felipe's assignment is not established in this record.

## Procedure and scope

Read Docs/SETUP.md, Docs/Local-Setup.md, Members/Courses-Schedules/Grades architecture notes, SOA_Service_Diagram.md, Docs/Threat-Model.md and Docs/Security-Verification.md before implementation review. Applied our Project Review skill and read-only Code Review role to selected authentication, authorization, picture, client, persistence and test files at the pinned SHA. The coordinator independently checked the reported paths, build failure and HTTP authorization behavior. This AI verification is not human approval.

## Reproduced validation

SDK 10.0.400, Windows PowerShell. [Raw evidence and commands](evidence/milestone-4-part-2/README.md).

| Check | Result |
|---|---|
| dotnet restore McGillPortal_ProjWeb3.slnx | Passed |
| dotnet build McGillPortal_ProjWeb3.slnx --no-incremental --no-restore | FAILED: 0 warnings, 1 error, CS0117 in contract test line 46 |
| dotnet test McGillPortal_ProjWeb3.slnx --no-restore, with TRX logger | FAILED overall due to that compilation error; three compilable projects ran |
| Unit project | 660 passed, 0 failed, 0 skipped |
| Integration project | 440 passed, 0 failed, 0 skipped |
| Client project | 308 passed, 0 failed, 0 skipped |
| Executed test total | **1,408 passed, 0 failed, 0 skipped** |
| Contract project, including its cross-device tests | **Unexecuted: compilation blocked**, not skipped or passed |
| Additional signed-token diagnostic probes | Three secure-behavior expectations violated: other-member public deletion, missing-member public deletion, nonstaff private-to-public update |
| API Development startup | Passed using dedicated LocalDB database McGillPortal_Review_20261130_Codex; migrations and fictional seed applied only there; database removed after checks |
| Live API HTTP smoke | /health 200 Healthy; unauthenticated /api/members/me 401; unauthenticated /api/events 401 |
| SETUP.md frontend target | Failed: McGillPortal.Web path does not exist |
| Real Keycloak/client two-browser and picture restart journey | Unexecuted: Docker unavailable; no substitute session or persistence claim |
| Production TLS, deployed permissions | Unexecuted; localhost HTTP smoke is not a TLS check |

The reviewed team's 1,403-pass result at an earlier feature SHA is historical evidence, not the result at this integration SHA. Their manual M10-M14 results are attributed to their team; we did not independently repeat them. LocalDB startup does not demonstrate the authenticated picture journey. No project was repaired to make tests pass.

## Findings and work-item disposition

All four are evidence-backed findings and finished drafts, **confirmed by Dylan in chat on 2026-11-30**. No items filed and no external owner assigned. [Finished work-item drafts](milestone-4-mcgill-work-items.md).

| ID | Severity / area | Finding | Evidence | Disposition |
|---|---|---|---|---|
| F1 | P1 / authorization | Reject deletion of another member's public event | EventRepository.cs:44-54 uses visibility OR ownership for DELETE; signed different-member and missing-member calls returned 204; re-read of victim's event 404 | Draft, owner-team fix pending |
| F2 | P1 / authorization | Reject nonstaff promotion of a private event to public | EventsController.cs:37-38 guards public POST; Update:44-51 lacks equivalent guard; EventRepository.cs:37 saves visibility. Student public POST 403, private POST 201, public PUT 200, public read-back true | Draft, owner-team fix pending |
| F3 | P1 / tests | Restore contract test compilation after removing caller-supplied author | EventPostContractTests.cs:46 initializes PostRequest.Author; ApiModels.cs:251 onward has no property. Reproduced CS0117 blocks build and the contract suite | Draft, owner-team fix pending |
| F4 | P2 / agent guidance (startup documentation) | Correct the current integration startup guide | SETUP.md:16-17 nonexistent frontend; :29-31/:66 wrong configuration key; :40 missing root Compose; Local-Setup.md:39-40 switches to an earlier milestone branch | Draft, owner-team fix pending |

Existing-item search: local .claude/issues and referenced docs/tests searched for these behaviors; no matching finished local item found. This is not a tracker duplicate search. Read-only Azure WIQL query for open event/contract/setup items returned HTTP 203 HTML sign-in, not JSON. No Azure connector/CLI access is configured here. A second read-only attempt using the already configured Git credential received HTTP 401; no tracker access was established and no credentials were printed or saved. The owning team must search before creating, append evidence to an existing item when appropriate, link to Milestone 4, and assign its own owner. Endpoint/status in evidence.

## Areas checked and limits

- Authentication: production JWT validates issuer, audience, signature and lifetime, with scope policies and fallback authentication. Existing JwtValidationTests cover expired, wrong key/issuer/audience, unsigned and altered payload. Additional probes retained the real JwtBearer handler with disposable test signing metadata.
- Authorization: Members picture writes derive member identity from validated claims; cross-member reads are denied before returning bytes. Course/grade ownership and staff-only member management have tests. Events contain F1/F2; passing scope checks do not prove object/state authorization.
- Secrets/configuration: inspected tracked appsettings, client configuration, local realm and Compose guidance, bearer handler and logging paths. Local fictional accounts and admin/admin are documented development-only; confidential client secret belongs in user-secrets. No new live secret finding established. This is not a forensic complete-history secret audit.
- Pictures: 2 MB and PNG/JPEG/WebP signature/type validation, own-only routes, private no-store/nosniff, one database save and failure retention tests exist. ProfilePictureStore and migration provide SQL persistence. Integration tests passed; contract/device tests were compilation blocked and real two-browser behavior unexecuted here.
- Layering: Domain has no EF or ASP.NET dependency; Data references Domain; API references Data/Domain; Client has no project references and communicates over HTTP. No framework or directory preference filed.
- Guidance: reviewed their agents and procedures read-only. Their broad security/endpoint check does not explicitly demand public/private transition and delete ownership coverage; recommend that check in F1/F2. Their files remain unchanged.

## Considered and rejected candidates

| Candidate | Decision and reason |
|---|---|
| No complete image decoding | Not filed: signature-only validation is disclosed in threat model I2 as a residual risk; no demonstrated exploit or undisclosed requirement violation established |
| Posts audience not used as read boundary / staff edits another staff post | Not filed: reviewed product guidance does not establish audience privacy or creator-only staff mutation. Requires product-policy clarification, not an assumed security rule |
| Tokens stored in authentication cookie | Not filed as plaintext exposure: protected HttpOnly/Secure auth ticket transport is implemented; no plaintext token leak demonstrated |
| Domain layering or client direct database access | Rejected: project dependencies and inspected paths comply |
| Missing JWT signature/issuer/audience/expiry checks | Rejected: explicit production validation and real-handler negative tests exist |
| Picture cross-owner access | Rejected: token-derived identity, owner equality guard, private response headers and automated checks exist |
| LocalDB failed non-elevated registry listing | Rejected as project defect: elevated tool access worked, and isolated database migrations/startup succeeded |
| Missing Docker on reviewer machine | Environment blocker, not a code defect. F4 concerns independently incorrect project/configuration/Compose instructions |

## Our guidance changes and review gates

Initial skill/agent installation was preparation from the supplied milestone text; original course file contents were unavailable. Following F1/F2, added one general role constraint to our Code Review agent: assess operation x identity x resource-state authorization, including delete and visibility transitions, and require negative tests with unchanged-state read-back. This closes a repeatable gap without external names/routes or code.

F3: no additional guidance change: our existing checklist already requires a successful build/test run and API-contract checks; enforcing it exposed this error. F4: no additional change: Project Review already requires executing the exact startup instructions. Avoid duplicate checklist growth.

The read-only agent drafted candidates; the coordinator verified them. Human confirmer: **Dylan, 2026-11-30**, explicit response: "I confirm all four findings as Dylan". This is confirmation of the review findings, not a claim that Dylan reran the automated checks or performed a code-by-code inspection in this session. No post-merge review is described as pre-merge approval.

## Submission and remaining human actions

1. Completed: Dylan confirmed all four finished drafts on 2026-11-30. Keep the original evidence and owning-team disposition with any subsequently filed item.
2. Owning team searches authenticated Azure tracker, files/updates approved items and sends links (reviewers currently have no authenticated tracker access).
3. Teammate reviews our branch PR before merge. Git remote is GitHub, not Azure DevOps; any GitHub PR is a review venue, not proof the assignment's Azure PR requirement was waived. Obtain the accepted submission platform or Azure repository access.
4. Retain feature/milestone-4-part-2-review after merge. Submit the required reviewed PR link on Lea; no Lea submission or human approval is claimed here.

[PR/submission draft](milestone-4-part-2-submission.md). [Our app startup guide](run-milestone-4-demo.md). Preparation history is preserved in commit 59c3b9a; teammate record preserved through merge history.

## Final artifact review

Read-only reviewer checked the report against source paths and reproduced results. Fixed: corrected the malformed-image residual-risk citation from I1 to I2; narrowed the tracker evidence claim to endpoint/status because the query body was not retained in that log. Deferred: owning-team fixes/issue links, authenticated tracker search, real Keycloak/device/persistence checks and platform/submission requirements. No outstanding factual correction from that artifact review is being represented as a passed external check.

GitHub review venue: [draft PR #96](https://github.com/Web-III-Team/Web_III_FinalProject/pull/96), opened 2026-11-30; not merged, teammate approval pending. This is not an Azure DevOps PR or a Lea submission.

## PR target correction — November 30

PR #96 now targets feature/milestone-4-security. The branch creation history is retained. A prospective three-way merge completed without conflicts, and its src/ and tests/ trees exactly match the security target: no application or test files would be removed or changed by this review PR. No integration merge or teammate approval is claimed; draft/review gates remain in place.

## Conflict resolution and merge authorization — November 30

After PR #100 merged into feature/milestone-4-security at eb126f1, PR #96's Code Review checklist conflicted with the incoming-review response. Combined both versions: retain wrong-audience, owner/state transition, upload/resource-limit checks and the rule that public readability does not grant mutation permission. Imported all current security-branch work, including incoming evidence and tracking. Application and test trees are checked against the target without modifications.

Dylan explicitly requested resolving conflicts and merging PR #96. That authorizes the merge action but is not represented as an independent teammate's pre-merge approval. No new live checks or tests are claimed for this guidance-only resolution; existing source-pinned results remain attributed to their prior runs. Retain the Part 2 branch after merge.
