# US-REG-02: Register for and cancel an event

Status: Draft / unpublished / not implemented.
Owner: Dylan.
Parent epic: M3-DYLAN (local placeholder).

As a student, I want to register for an open event and cancel my own registration so I can manage my place.

## Acceptance criteria

- [ ] Student identity comes from the validated token, never a submitted studentId.
- [ ] Signup succeeds only within the agreed UTC window and available capacity.
- [ ] Concurrent requests cannot overbook or create duplicate active signups.
- [ ] Students can read/cancel their own registration; other students are denied.
- [ ] Cancellation is idempotent and releases capacity; React reflects success and conflict states.

Implementation tasks: [issue draft](../issues/us-reg-02.md).
