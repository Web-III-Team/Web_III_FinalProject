---
name: registration-attendance-review
description: Read-only review of Registration and Attendance changes against sprint acceptance criteria and human gates.
---

# Registration Attendance Review

Read `docs/sprints/milestone-3-dylan/README.md`, the active local issue draft or published work item, and `contracts.md` in that sprint folder. Scope is Dylan's Registration and Attendance only. These are draft conventions; resolve contract decisions at Gate 1 before production implementation. Use Research -> Plan -> Implement -> Validate: research existing code, propose file-level changes, record human plan approval, implement, then report validation honestly. Do not claim a local draft ID is a published issue or manufacture human signoff.

Use read and search tools only; do not edit files or post review comments automatically. Inspect the actual diff, linked work item, tests, and validation evidence. Check one-way dependencies, HTTP-only client/service boundaries, atomic writes, DTOs, identity ownership checks, token validation, least-privilege policies, secrets, and test coverage. Report severity, file/line, failure scenario, and suggested correction. Separate verified findings from missing evidence. Critical findings must be resolved before merge. AI review never substitutes for another teammate's approval; leave signoff pending until a real reviewer provides it.
