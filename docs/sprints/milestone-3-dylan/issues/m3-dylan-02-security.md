# M3-DYLAN-02: Secure Registration and Attendance

Status: Published / open / not started. Owner: Dylan. Parent: #16.
User story: As a student or staff member, I want sign-in and operation-specific access control so only permitted users can act on registration and attendance records.
Dependency: M3-DYLAN-01; agreed identity-provider and permission contracts.

## Acceptance criteria

- [ ] React uses the agreed authorization-code/PKCE login; no client secret or provider passwords in APIs.
- [ ] Both APIs validate JWT signature, issuer, audience and expiry with the framework bearer handler.
- [ ] Named least-privilege policies and ownership checks protect documented operations.
- [ ] Missing/invalid/expired/wrong-issuer/wrong-audience tokens fail; missing/wrong permissions return 403; correct permissions succeed.
- [ ] Explicit public health endpoints remain anonymous.
- [ ] Flow, environment settings without secrets, endpoint/policy mapping and test results are documented.

## Tasks (Dylan; draft estimates)

- [ ] T1: Confirm provider claims, audiences, role/permission assignment and inter-service credentials with team (3h).
- [ ] T2: Configure JWT bearer validation and policy definitions in both APIs (3h).
- [ ] T3: Apply ownership/staff rules and validated identity extraction (3h).
- [ ] T4: Integrate shared React PKCE login and token-bearing HTTP requests (3h).
- [ ] T5: Exercise real bearer validation and policy matrix with automated tests (4h).
- [ ] T6: Document security configuration and verify no secrets in diff (2h).

Gate 1 plan approval: pending. Gate 2 checks: pending. Agent review: pending. Gate 3 peer approval: pending. Published work item: [#18](https://github.com/Web-III-Team/Web_III_FinalProject/issues/18). Implementation PR: pending.
