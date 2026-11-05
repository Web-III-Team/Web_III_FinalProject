---
name: registration-attendance-data
description: Implement EF Core persistence for Registration and Attendance with service-owned PostgreSQL schemas.
---

# Registration Attendance Data

Read `docs/sprints/milestone-3-dylan/README.md`, the active local issue draft or published work item, and `contracts.md` in that sprint folder. Scope is Dylan's Registration and Attendance only. These are draft conventions; resolve contract decisions at Gate 1 before production implementation. Use Research -> Plan -> Implement -> Validate: research existing code, propose file-level changes, record human plan approval, implement, then report validation honestly. Do not claim a local draft ID is a published issue or manufacture human signoff.

Modify only src/Registration.Data/ and src/Attendance.Data/. Reference the owning Domain project only; no API or ASP.NET Core dependencies. Add DbContext, Fluent configurations, repositories, and migrations. Use registration and attendance schemas respectively; no cross-service queries or foreign keys. Enforce capacity and uniqueness atomically under concurrent requests, with transactions and database constraints. Recheck mutable state within the write transaction while keeping business decisions in Domain/application services. Use no-tracking reads where appropriate. Never treat sample/in-memory tests as PostgreSQL verification or fall back to samples on database failure. Keep secrets outside source control; report migration application separately from migration generation.
