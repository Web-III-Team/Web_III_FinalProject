# Draft issue: Register for and cancel an event

Local ID: US-REG-02. Status: Published, open, not started.
Owner: Dylan. Parent: #16. Published issue: [#22](https://github.com/Web-III-Team/Web_III_FinalProject/issues/22).
User story and acceptance criteria: [story](../user-stories/us-reg-02.md).
Dependencies: M3-DYLAN-01, M3-DYLAN-02; US-REG-01.

## Technical tasks (all assigned to Dylan; estimates are draft effort)

- [ ] US-REG-02-T1: Domain: define signup/cancellation state transitions and window rules. Estimate: 2–4 hours.
- [ ] US-REG-02-T2: Data: implement atomic capacity reservation, active-signup uniqueness, cancellation. Estimate: 2–4 hours.
- [ ] US-REG-02-T3: API: implement signup/read/cancel DTOs, token identity, ownership policies. Estimate: 2–4 hours.
- [ ] US-REG-02-T4: Frontend: implement signup, own-registration display, and cancellation. Estimate: 2–4 hours.
- [ ] US-REG-02-T5: Tests: cover boundary times, concurrent capacity/duplicates, ownership, repeat cancellation, UI failures. Estimate: 2–4 hours.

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
