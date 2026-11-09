# Published Registration and Attendance backlog

Owner: @DylanMassouras. Published November 4, 2026 (America/Toronto).

Epic: [#16](https://github.com/Web-III-Team/Web_III_FinalProject/issues/16).

| Work item | GitHub issue | State |
|---|---|---|
| Establish the two-service layered foundation | [#17](https://github.com/Web-III-Team/Web_III_FinalProject/issues/17) | Open / foundation implemented; remaining gates pending |
| Secure Registration and Attendance | [#18](https://github.com/Web-III-Team/Web_III_FinalProject/issues/18) | Open / local security implemented; live integration pending |
| Manage check-in sessions | [#19](https://github.com/Web-III-Team/Web_III_FinalProject/issues/19) | Open / not started |
| Check in a registered attendee | [#20](https://github.com/Web-III-Team/Web_III_FinalProject/issues/20) | Open / not started |
| Configure event registration | [#21](https://github.com/Web-III-Team/Web_III_FinalProject/issues/21) | Open / not started |
| Register for and cancel an event | [#22](https://github.com/Web-III-Team/Web_III_FinalProject/issues/22) | Open / not started |

Each work item is assigned to DylanMassouras and includes its user story, acceptance criteria, engineering task checklist, and pending human gate records. There are 31 technical checklist tasks; they are not separate GitHub sub-issues. Local US-/M3- identifiers remain planning aliases.

Dependency order: #17 foundation -> #18 security -> #21 registration setup -> #22 signup/cancel. #19 sessions depends on foundation/security; #20 check-in depends on sessions and the agreed Registration eligibility contract.

## Outstanding tracking setup

The connector supports issues but has no GitHub Projects operations. No Projects board was inspected, created, or updated. Add #16–#22 to the team's agreed board and record its URL here. This document is an issue index, not proof of a published board.

Remote issues show Jaden's Venue Booking and Feedback work targets a branch named Milestone3. Before implementation, inspect that branch and confirm the integration base; the current local milestone branch was created from main. No branch switch, merge or rebase was performed during publication.

Next implementation work item: #21 registration setup. Security #18 and foundation #17 remain open for live integration and their outstanding gates; see security-setup.md and foundation-validation.md.

Implementation checkpoint: Milestone3 merged at 3bae8e7 after Dylan approved the plan. Backend fe042e8 and React shell 1e45864 are committed. See [foundation validation](foundation-validation.md) for results and outstanding work.
