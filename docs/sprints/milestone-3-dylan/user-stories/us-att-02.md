# US-ATT-02: Check in a registered attendee

Status: Draft / unpublished / not implemented.
Owner: Dylan.
Parent epic: M3-DYLAN (local placeholder).

As authorized event staff, I want to check in a valid registration so attendance records reflect actual participation.

## Acceptance criteria

- [ ] Check-in verifies an active matching-event registration through Registration HTTP.
- [ ] Wrong-event, cancelled, or missing registrations are rejected without a write.
- [ ] Concurrent duplicate requests produce only one attendance record.
- [ ] Registration outage returns 503 and saves nothing.
- [ ] Authorized attendance lookup works; unauthorized lookup is denied.
- [ ] The React check-in form handles success, duplicates, closed sessions, and dependency failure.

Implementation tasks: [issue draft](../issues/us-att-02.md).
