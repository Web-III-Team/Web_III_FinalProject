# Milestone 4 confirmed-findings tracker

Updated 2026-11-30. Tracking records are not proof a fix is implemented or merged. No application/test code changes in this tracking checkpoint.

## Incoming findings about our application

Verified against runtime source 9750ecb. [Full triage and evidence](milestone-4-incoming-review-response.md). GitHub issue states below were checked on November 30; each issue is the live source of status.

| Finding | Severity / area | Live issue | Status and closing evidence |
|---|---|---|---|
| F1a image dimension limits | P2 / profile picture | [#97](https://github.com/Web-III-Team/Web_III_FinalProject/issues/97), Milestone 4 | Open, accepted; implement/document limits, validator and HTTP tests, unchanged state after rejection, reviewed merge |
| F1b upload throttling | P2 / profile picture | [#98](https://github.com/Web-III-Team/Web_III_FinalProject/issues/98), Milestone 4 | Open, accepted; document rate/window, per-user isolation, 429/retry and deterministic regression tests, reviewed merge |
| F2 current threat model | P2 / guidance/docs | [#99](https://github.com/Web-III-Team/Web_III_FinalProject/issues/99), historical #37 | Open follow-up; proposed correction and archived history in [PR #100](https://github.com/Web-III-Team/Web_III_FinalProject/pull/100), pending teammate review/merge |
| F3 current automated evidence | P2 / tests/evidence | [#99](https://github.com/Web-III-Team/Web_III_FinalProject/issues/99), historical #73 | Fresh 769 passed / 0 failed / 16 skipped capture exists in PR #100; evidence-index review/merge pending |
| F3 original live-demo details | P2 / evidence | [#99](https://github.com/Web-III-Team/Web_III_FinalProject/issues/99), historical #58 | Exact original test SHA, storage mode and success screenshots remain unavailable. Preserve human-reported behavioral passes; obtain attributable artifacts or an explicit submission disposition |
| F4 review/testing guidance | P2 / agent guidance | [#99](https://github.com/Web-III-Team/Web_III_FinalProject/issues/99) | Proposed wrong-audience, ownership and upload-failure checks in PR #100, pending teammate review/merge |

No duplicate dimension issue: reused #97. #97 was added to the same Milestone 4 milestone as #98/#99. Prior #37/#73/#58 closures are retained as history, not treated as completion of new follow-up. No runtime control was added by documentation changes. Incoming reviewing-team second-teammate confirmation was pending in the original package; this tracker does not invent it.

## Outgoing findings we confirmed about McGill

Dylan confirmed all four findings on November 30. Exact reviewed main commit: 8e1649a4d21795f3473fe97d766ee898f6334e46. [Finished evidence-backed drafts and acceptance criteria](https://github.com/Web-III-Team/Web_III_FinalProject/blob/feature/milestone-4-part-2-review/docs/milestone-4-mcgill-work-items.md) are preserved in [PR #96](https://github.com/Web-III-Team/Web_III_FinalProject/pull/96). Their source remains unchanged.

| Finding | Severity / area | Tracking disposition | Next action |
|---|---|---|---|
| F1 deletion of another member's public event | P1 / authorization | Confirmed finished draft, Azure item link pending | McGill searches existing items, adds evidence or files it, assigns its own owner, returns link |
| F2 nonstaff private-to-public event update | P1 / authorization | Confirmed finished draft, Azure item link pending | Same owning-team duplicate search/filing process |
| F3 contract test compilation failure | P1 / tests | Confirmed finished draft, Azure item link pending | Same; retain exact failing command and integration SHA |
| F4 integration startup instructions | P2 / guidance/docs | Confirmed finished draft, Azure item link pending | Same; retain documented command/path/configuration evidence |

Read-only tracker attempts previously returned a sign-in response and HTTP 401. No authenticated Azure item creation is claimed, no external owner assigned and no duplicate issues created in our own repository to impersonate their tracker. The assignment permits submitting finished drafts when reviewers cannot file them. Replace pending links only after the owning team supplies actual work-item URLs.

## Review/submission gates

Both PR #96 and PR #100 were open drafts, not merged, when checked for this update. Obtain teammate review before merging and retain the required branch. The Azure DevOps PR/accepted GitHub alternative and Lea submission requirements remain separate. Issue tracking alone does not supply those approvals or submission evidence.
