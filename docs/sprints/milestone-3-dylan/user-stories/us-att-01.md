# US-ATT-01: Manage check-in sessions

Status: Draft / unpublished / not implemented.
Owner: Dylan.
Parent epic: M3-DYLAN (local placeholder).

As authorized event staff, I want to open and close check-in sessions so attendance is recorded only during an authorized session.

## Acceptance criteria

- [ ] Opening creates one session per event; duplicate opening returns 409.
- [ ] Closing an existing session is idempotent.
- [ ] Closed or missing sessions reject check-ins.
- [ ] Only authorized staff may open/close sessions under the agreed event access policy.
- [ ] The React staff view clearly displays session state and failed operations.

Implementation tasks: [issue draft](../issues/us-att-01.md).
