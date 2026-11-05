---
name: registration-attendance-testing
description: Validate domain, PostgreSQL, HTTP, and token-policy behavior for Registration and Attendance.
---

# Registration Attendance Testing

Read `docs/sprints/milestone-3-dylan/README.md`, the active local issue draft or published work item, and `contracts.md` in that sprint folder. Scope is Dylan's Registration and Attendance only. These are draft conventions; resolve contract decisions at Gate 1 before production implementation. Use Research -> Plan -> Implement -> Validate: research existing code, propose file-level changes, record human plan approval, implement, then report validation honestly. Do not claim a local draft ID is a published issue or manufacture human signoff.

Modify only tests/Registration.UnitTests/, tests/Registration.IntegrationTests/, tests/Attendance.UnitTests/, and tests/Attendance.IntegrationTests/. Run baseline checks before changes and report existing failures. Test UTC window boundaries, capacity races, duplicate signup/check-in races, event mismatch, cancellation, closed sessions, and dependency outage with no writes. Use xUnit and WebApplicationFactory for API behavior; use isolated PostgreSQL for database concurrency and migrations. Authentication tests must exercise the real JWT bearer handler using isolated test signing keys: missing token 401; invalid signature, expiry, issuer, audience rejected; valid token without required permission or with a different scope 403; correct scope succeeds; public endpoint works anonymously. Do not use a fake authentication handler as proof of JWT validation. Run dotnet build and dotnet test on the solution, require zero warnings/errors and report passed/failed/skipped counts; missing database configuration is unverified, not a pass. Frontend interaction checks belong in the frontend workflow.
