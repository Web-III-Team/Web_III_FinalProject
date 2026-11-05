# M3-DYLAN-01: Establish the two-service layered foundation

Status: Published / open / in progress. Owner: Dylan. Parent: #16.
User story: As a developer, I want independent layered Registration and Attendance projects so their features can be implemented and tested without coupling service internals.

## Acceptance criteria

- [x] Both services have Domain/Data/Api projects and unit/integration test projects in the solution.
- [x] Dependencies are one-way; each API starts independently.
- [ ] EF Core migrations own separate schemas; no cross-service database access.
- [x] React client foundation supports these two services through configurable HTTP URLs.
- [x] Startup instructions and baseline build/test results are recorded.

## Tasks (Dylan; draft estimates)

- [ ] T1: Review endpoint, dependency and ownership contracts with teammates (2h).
- [x] T2: Scaffold six backend projects and four test projects (2h).
- [x] T3: Configure EF Core schema ownership and non-secret environment settings (3h).
- [ ] T4: Coordinate/create React client shell and API clients (3h).
- [x] T5: Verify independent startup, dependency boundaries and clean build (2h).

Gate 1 plan approval: approved by Dylan in chat on November 4, 2026. Gate 2: Dylan's November 5 code review and ongoing app testing are recorded in [Gate 2 review](../gate-2-review.md); remaining checks are disclosed there. Agent review: pending. Gate 3 peer approval: pending. Published work item: [#17](https://github.com/Web-III-Team/Web_III_FinalProject/issues/17). Implementation PR: pending. Do not claim completion from scaffolding alone.

Implementation and verification: see [foundation validation](../foundation-validation.md). Client creation is complete; T4 remains open for team coordination. Migrations, live database verification, and human review remain pending.
