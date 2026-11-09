# Draft issue: Configure event registration

Local ID: US-REG-01. Status: Published, open, not started.
Owner: Dylan. Parent: #16. Published issue: [#21](https://github.com/Web-III-Team/Web_III_FinalProject/issues/21).
User story and acceptance criteria: [story](../user-stories/us-reg-01.md).
Dependencies: M3-DYLAN-01, M3-DYLAN-02; approved external contracts where applicable.

## Technical tasks (all assigned to Dylan; estimates are draft effort)

- [ ] US-REG-01-T1: Domain: model registration settings and validate capacity/window. Estimate: 2–4 hours.
- [ ] US-REG-01-T2: Data: add EF Core settings mapping, unique event constraint, migration, repository. Estimate: 2–4 hours.
- [ ] US-REG-01-T3: API: add configuration/read DTOs, published-event HTTP check, policies, OpenAPI. Estimate: 2–4 hours.
- [ ] US-REG-01-T4: Frontend: add accessible settings form and availability display. Estimate: 2–4 hours.
- [ ] US-REG-01-T5: Tests: cover validation, duplicate setup, dependency outage/no write, policies, and UI states. Estimate: 2–4 hours.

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
