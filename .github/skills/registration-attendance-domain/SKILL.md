---
name: registration-attendance-domain
description: Implement pure Registration and Attendance entities and business rules for the milestone sprint.
---

# Registration Attendance Domain

Read `docs/sprints/milestone-3-dylan/README.md`, the active local issue draft or published work item, and `contracts.md` in that sprint folder. Scope is Dylan's Registration and Attendance only. These are draft conventions; resolve contract decisions at Gate 1 before production implementation. Use Research -> Plan -> Implement -> Validate: research existing code, propose file-level changes, record human plan approval, implement, then report validation honestly. Do not claim a local draft ID is a published issue or manufacture human signoff.

Modify only src/Registration.Domain/ and src/Attendance.Domain/. Domain has no external package or outer-layer dependencies. Registration requires positive capacity, opensAt < closesAt, no duplicate active signup, and no overbooking. Proposed window is opensAt <= now < closesAt in UTC. Attendance requires an open session, matching active registration, and no duplicate check-in. Keep remote eligibility checks in API application services, not Domain. Identify domain test cases for the testing agent; do not edit tests from this role.
