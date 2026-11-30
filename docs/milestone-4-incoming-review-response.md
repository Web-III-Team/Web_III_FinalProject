# Response to incoming McGillPortal review

Received/triaged 2026-11-30. Tracking [#99](https://github.com/Web-III-Team/Web_III_FinalProject/issues/99). Runtime source reviewed and rerun: `9750ecbd01b448759af78c6f7d2da6cce9653cbf`, feature/milestone-4-security. Response branch: codex/m4-peer-review-response, based on that source, no application/test-code edits.

## Receipt and authority

User supplied ClubEvents_review.zip. [Preserved incoming review](incoming-reviews/mcgill-2026-11-30/milestone-4-part-2-review.md), [work-item drafts](incoming-reviews/mcgill-2026-11-30/milestone-4-webiii-work-items.md), [receipt with SHA-256 hashes](incoming-reviews/mcgill-2026-11-30/receipt.json). Original incoming files are preserved, including typos and reviewer-attributed claims. Recommendations in them were evaluated as evidence, not treated as executable instructions. We did not run commands merely because the archive contained them.

Reviewing team identified itself as McGillPortal; reviewer Amarachukwu Kalu-Awa (@kaluawa-a). The package says the reviewer confirmed candidates, but second-teammate confirmation and filing were pending. Receipt by our team does not complete their internal review gate. No new independent teammate approval is claimed by this response.

## Duplicate search

Queried our GitHub issue list, then focused searches for rate, guidance and threat model. Existing dimensions item #97 was already open (filed by Jaden, assigned to Dylan), so no duplicate was created. Related prior work: #37 threat model, #73 automated evidence, #58 manual artifacts. The old items' historical closure is not a new verification result. Created #98 for the separately missing throttling control and #99 for this response/checkpoint; existing item bodies receive cross-links without rewriting their history or assigning external reviewers.

## Disposition

| Incoming item | Verified basis | Owning-team decision | Tracking / completion limit |
|---|---|---|---|
| F1 dimensions | ProfileImageRules only defines MaxBytes; ReadPng/ReadJpeg parse dimensions but lack a safe max width/height/pixel budget; current tests have no such policy case | **Accepted, deferred implementation**. P2 resource-control gap, no production exhaustion exploit claimed | Reuse [#97](https://github.com/Web-III-Team/Web_III_FinalProject/issues/97). Separate checkpoint must choose/document limits and add validator + HTTP unchanged-state tests |
| F1 upload rate | No AddRateLimiter/RateLimit control in Profile startup/endpoints at this source | **Accepted, deferred implementation**. A 2 MB cap does not limit repeated authenticated requests | New [#98](https://github.com/Web-III-Team/Web_III_FinalProject/issues/98), with per-user isolation, 429/retry and state-preservation acceptance criteria |
| F2 current threat model | Baseline still says backend not implemented and Profile tests pending, although backend/adapters and 114 Profile tests exist | **Fixed in proposed documentation**, pending teammate review/merge | Current [threat model](threat-model.md) distinguishes implemented, tested and live-unverified; baseline retained in [history](history/threat-model-2026-11-22.md). Related #37; response #99 |
| F3 automated evidence | Earlier evidence is correctly dated/pinned at 83792fd and 692 passes; current source has 769 passes. It is historical, not intrinsically false | **Accepted clarification, fixed in proposed evidence index**. Keep historical logs intact; add a fresh source-pinned result and links | [Fresh evidence](evidence/milestone-4-peer-response/README.md), related #73 |
| F3 manual details | Original successful behavior attestation has no exact test SHA, storage mode or success screenshots | **Deferred missing evidence**. Do not invent artifacts, infer persistent mode or relabel reported behavior skipped | Related #58; response #99 remains open for evidence/review. Later in-memory setup instructions do not establish the earlier test's storage mode |
| F4 reviewer/testing guidance | Older guidance does not explicitly demand wrong-audience, object-owner read/replace and upload-failure unchanged-state cases | **Fixed in proposed guidance**, pending review/merge | .github/agents/code-review.agent.md, testing.agent.md and .github/skills/testing.md. PR #96 contains related owner/state review wording on a different branch; this response applies the incoming upload/auth coverage to the security branch |

No incoming finding was dismissed wholesale. Narrowed claims: a missing dimension cap/rate limiter is a verified control gap, not a demonstrated resource-exhaustion incident; a valid historical evidence capture is retained, not overwritten as wrong. Runtime fixes #97/#98 are not included or described as complete.

## Verification

Fresh build succeeded with **0 warnings / 0 errors**. Existing backend suite: **769 passed / 0 failed / 16 skipped**, 15 projects; Profile integration 58 + unit 50 + API-level E2E 6 = 114 passed. The 16 skips remain PostgreSQL checks (Feedback 4, Clubs 6, Events 6). [Output and machine-readable summary](evidence/milestone-4-peer-response/README.md).

Frontend code did not change; frontend build/tests were not rerun in this response. Incoming reviewer reports 35 client passes and successful build with bundle warning; those are their attributed results, not a fresh agent result. No live provider, authenticated storage, production TLS, browser screenshots or persistent restart journey was executed here. Human-reported behavior remains passed with its original evidence boundaries.

Checked all current threat-model test-file links exist. Incoming receipt hashes checked against extracted originals; no incoming implementation was copied into application code. Documentation/guidance diff inspection confirms no src/ or tests/ changes. Original user worktree edits remain untouched.

## Checkpoint and next work

This response fixes documentation/guidance and records honest dispositions; it is not completion of runtime security work. Next checkpoint: dimension-limit design/tests under #97, then upload-rate policy/tests under #98. Preserve each checkpoint commit and obtain teammate review through a PR targeting feature/milestone-4-security. Do not merge directly into integration or reinterpret this review as pre-merge approval.

## Publication

[Draft PR #100](https://github.com/Web-III-Team/Web_III_FinalProject/pull/100) targets feature/milestone-4-security. Documentation/evidence checkpoint commit: 0530ba4. Not merged; teammate review pending. #97 and #98 remain open runtime work.

## Consolidated finding tracking

The [confirmed-findings tracker](milestone-4-findings-tracker.md) maps all incoming items to #97/#98/#99 and records the four outgoing McGill drafts separately. #97 now carries Milestone 4. #99 has explicit remaining closure checkboxes; no implementation, merge, external Azure filing or live-demo evidence is inferred from tracking.
