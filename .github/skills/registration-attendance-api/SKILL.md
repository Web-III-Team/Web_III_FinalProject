---
name: registration-attendance-api
description: Implement Registration and Attendance REST contracts, orchestration, and bearer-token policies.
---

# Registration Attendance Api

Read `docs/sprints/milestone-3-dylan/README.md`, the active local issue draft or published work item, and `contracts.md` in that sprint folder. Scope is Dylan's Registration and Attendance only. These are draft conventions; resolve contract decisions at Gate 1 before production implementation. Use Research -> Plan -> Implement -> Validate: research existing code, propose file-level changes, record human plan approval, implement, then report validation honestly. Do not claim a local draft ID is a published issue or manufacture human signoff.

Modify only src/Registration.Api/ and src/Attendance.Api/. Keep endpoints thin, return DTOs, and orchestrate repositories and pure domain rules through application services. Use HTTP for Event Planning and Registration dependency checks; return 503 and save nothing when a required dependency fails. Use framework JWT bearer validation for signature, issuer, audience, and expiry; authentication precedes authorization. Configure authority/audience per environment. Use named least-privilege policies and derive identity from validated claims. Do not equate Supabase authenticated role with every operation permission. Test authorization separately from authentication; coordinate tests with the testing agent.
