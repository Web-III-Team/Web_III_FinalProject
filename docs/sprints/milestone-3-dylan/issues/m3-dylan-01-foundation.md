# M3-DYLAN-01: Establish the two-service layered foundation

Status: Published / open / not started. Owner: Dylan. Parent: #16.
User story: As a developer, I want independent layered Registration and Attendance projects so their features can be implemented and tested without coupling service internals.

## Acceptance criteria

- [ ] Both services have Domain/Data/Api projects and unit/integration test projects in the solution.
- [ ] Dependencies are one-way; each API starts independently.
- [ ] EF Core migrations own separate schemas; no cross-service database access.
- [ ] React client foundation supports these two services through configurable HTTP URLs.
- [ ] Startup instructions and baseline build/test results are recorded.

## Tasks (Dylan; draft estimates)

- [ ] T1: Review endpoint, dependency and ownership contracts with teammates (2h).
- [ ] T2: Scaffold six backend projects and four test projects (2h).
- [ ] T3: Configure EF Core schema ownership and non-secret environment settings (3h).
- [ ] T4: Coordinate/create React client shell and API clients (3h).
- [ ] T5: Verify independent startup, dependency boundaries and clean build (2h).

Gate 1 plan approval: pending. Gate 2 checks: pending. Agent review: pending. Gate 3 peer approval: pending. Published work item: [#17](https://github.com/Web-III-Team/Web_III_FinalProject/issues/17). Implementation PR: pending. Do not claim completion from scaffolding alone.
