# Draft issue: Check in a registered attendee

Local ID: US-ATT-02. Status: Implemented and merged; live integration and formal peer-signoff evidence remain pending (updated November 9, 2026).
Owner: Dylan. Parent: #16. Published issue: [#20](https://github.com/Web-III-Team/Web_III_FinalProject/issues/20).
User story and acceptance criteria: [story](../user-stories/us-att-02.md).
Dependencies: M3-DYLAN-01, M3-DYLAN-02; US-ATT-01 and agreed Registration eligibility contract.

## Technical tasks (all assigned to Dylan; estimates are draft effort)

- [ ] US-ATT-02-T1: Domain: define check-in invariants and attendance model. Estimate: 2–4 hours.
- [ ] US-ATT-02-T2: Data: persist attendance with unique registration and atomic session-state checks. Estimate: 2–4 hours.
- [ ] US-ATT-02-T3: API: implement check-in/read DTOs, Registration HTTP eligibility and access policies. Estimate: 2–4 hours.
- [ ] US-ATT-02-T4: Frontend: implement staff check-in form and attendance result. Estimate: 2–4 hours.
- [ ] US-ATT-02-T5: Tests: cover wrong event, cancelled registration, outage/no write, concurrent duplicate check-in and close race. Estimate: 2–4 hours.

## Original planning checklist and gate placeholders

- Research: pending; record existing code, constraints, and dependency contracts.
- File-by-file plan: pending; Domain -> Data -> API -> frontend -> tests.
- Gate 1 developer plan approval: pending (name/date/evidence).
- Implementation commits: pending; use real #issue or AB#work-item IDs after publication.
- Gate 2: Dylan's November 5 code review and ongoing app testing are recorded in [Gate 2 review](../gate-2-review.md); live integration checks remain open.
- Validation: baseline/build/tests/frontend/database results pending; record skipped checks honestly.
- Read-only agent review: pending; resolve critical findings.
- Gate 3 other teammate approval: pending (reviewer/date/PR URL).

Done only after all linked acceptance criteria and tasks pass, evidence is attached, and another teammate approves the PR.

## Current implementation and review evidence — November 9

The feature is implemented and merged into Milestone3 via PR #30; PR #31 was closed as redundant. See [service readiness](../service-readiness.md) for implemented backend/frontend behavior and [combined validation](../../../milestone-3-integration.md) for 436 backend tests passed, 16 skipped, and 45 client tests passed. The original unchecked task/gate entries are not a claim that code is absent: full task acceptance, live database/identity-provider verification and formal peer signoff remain distinct from implementation. Dylan's local review is recorded in [Gate 2](../gate-2-review.md). His later broad team security-review attestation and the direct-merge process exception are recorded in [the team review](../../../milestone-3-team-review.md). No missing plan approval or individual signature has been invented.
