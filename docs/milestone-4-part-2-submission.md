# Milestone 4 Part 2 — PR and submission draft

Title: Milestone 4 Part 2: review McGillPortal security and update authorization review checks

Base: feature/milestone-4-security (retargeted at Dylan's request on 2026-11-30). Head: feature/milestone-4-part-2-review. Keep branch after merge.

Reviewed McGillPortal main at 8e1649a4d21795f3473fe97d766ee898f6334e46 read-only. Added evidence, four finished owning-team work-item drafts, rejected-candidate reasoning, reproducible diagnostic probes, and a focused operation/identity/resource-state authorization check in our Code Review agent. Preserved Jaden's separate review and the initial preparation history. No external implementation copied or fixed.

Validation: dependency restore passed; solution build failed (CS0117, 0 warnings/1 error). Three executable projects: 1,408 passed, 0 failed, 0 skipped. Contract project unexecuted due compilation. Three additional authorization probes reproduced two defects. Dedicated LocalDB migration/startup and health/unauthenticated checks succeeded. Real Keycloak/two-browser/restart-picture flow and production TLS unexecuted; Docker missing. Authenticated tracker duplicate search unavailable (initial HTML sign-in response, configured-credential attempt HTTP 401).

Work items: drafts at docs/milestone-4-mcgill-work-items.md; links pending owner-team duplicate search/filing. Human confirmer: Dylan, 2026-11-30, all four findings. Teammate pre-merge review: pending.

Required platform: assignment asks for Azure DevOps PR and Lea submission. Our remote is GitHub. A GitHub draft PR may organize review but does not satisfy the required Azure link without course acceptance. Azure repository/permission or explicit course acceptance is still needed. No PR approval, merge or Lea submission claimed.

## Reflection draft

Pinning the merged integration revision mattered: historical feature evidence reported a clean run, while this revision had a stale contract test that blocked part of the suite. Passing 1,408 available tests did not catch the two event authorization gaps; targeted probes across identity and public/private state did. AI helped inspect paths and reproduce candidates, while Dylan explicitly confirmed the resulting findings before any filing. Preserving the separate teammate review avoided overwriting concurrent work. Next time, exercise state transitions and public-resource mutations before accepting the security matrix, and provision review tooling before the session.

Dylan's perspective is pending. Ask what helped, what was confusing or unnecessary, and what to change next time; do not invent his answer.

GitHub review venue: [draft PR #96](https://github.com/Web-III-Team/Web_III_FinalProject/pull/96), opened 2026-11-30; not merged, teammate approval pending. This is not an Azure DevOps PR or a Lea submission.

## Felipe’s Home Service Booking Platform review

The [review record](milestone-4-home-service-booking-review.md) captures both peer commits, the 764 passing tests on the review branch, the rejected missing-feature candidate, and Felipe’s confirmation of the logout coverage gap. [Azure Boards Issue #62](https://dev.azure.com/2468641/Home%20Service%20Booking%20Platform/_workitems/edit/62) tracks the P2 follow-up. The [Testing Skill](../.github/skills/testing.md) now requires checking browser sign-out with the same signed-in session.
