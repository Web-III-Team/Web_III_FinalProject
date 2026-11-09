---
name: registration-attendance-frontend
description: Build React Registration and Attendance views and HTTP integration for Dylan’s milestone services.
---

# Registration Attendance Frontend

Read `docs/sprints/milestone-3-dylan/README.md`, the active local issue draft or published work item, and `contracts.md` in that sprint folder. Scope is Dylan's Registration and Attendance only. These are draft conventions; resolve contract decisions at Gate 1 before production implementation. Use Research -> Plan -> Implement -> Validate: research existing code, propose file-level changes, record human plan approval, implement, then report validation honestly. Do not claim a local draft ID is a published issue or manufacture human signoff.

Modify only src/ClubEvents.Client/ Registration/Attendance feature files and agreed shared client plumbing. Coordinate shared login/router ownership before changing shared files. Build registration setup, signup/cancel, and staff check-in/session views against agreed DTOs only. Client has no backend assembly references or direct database access. Use authorization-code flow with PKCE through the agreed provider; never embed client secrets. Handle loading, empty, success, 400, 401, 403, 404, 409, 503, and network failures; prevent duplicate submission. Use accessible labels and keyboard-operable controls. UI permission hiding is not API authorization.
