# Draft issue: Manage check-in sessions

Local ID: US-ATT-01. Status: Published, open, not started.
Owner: Dylan. Parent: #16. Published issue: [#19](https://github.com/Web-III-Team/Web_III_FinalProject/issues/19).
User story and acceptance criteria: [story](../user-stories/us-att-01.md).
Dependencies: M3-DYLAN-01, M3-DYLAN-02; approved external contracts where applicable.

## Technical tasks (all assigned to Dylan; estimates are draft effort)

- [ ] US-ATT-01-T1: Domain: define session open/closed transitions. Estimate: 2–4 hours.
- [ ] US-ATT-01-T2: Data: add session mapping, unique event constraint, migration, repository. Estimate: 2–4 hours.
- [ ] US-ATT-01-T3: API: implement open/read/close contracts and staff/event policies. Estimate: 2–4 hours.
- [ ] US-ATT-01-T4: Frontend: implement session controls and state display. Estimate: 2–4 hours.
- [ ] US-ATT-01-T5: Tests: cover duplicate open, repeated close, forbidden access, closed-session behavior. Estimate: 2–4 hours.

## R-PIV and human gate record

- Research: pending; record existing code, constraints, and dependency contracts.
- File-by-file plan: pending; Domain -> Data -> API -> frontend -> tests.
- Gate 1 developer plan approval: pending (name/date/evidence).
- Implementation commits: pending; use real #issue or AB#work-item IDs after publication.
- Gate 2: Dylan's November 5 code review and ongoing app testing are recorded in [Gate 2 review](../gate-2-review.md); live integration checks remain open.
- Validation: baseline/build/tests/frontend/database results pending; record skipped checks honestly.
- Read-only agent review: pending; resolve critical findings.
- Gate 3 other teammate approval: pending (reviewer/date/PR URL).

Done only after all linked acceptance criteria and tasks pass, evidence is attached, and another teammate approves the PR.
