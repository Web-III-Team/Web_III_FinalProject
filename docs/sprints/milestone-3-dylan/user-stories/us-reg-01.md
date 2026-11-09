# US-REG-01: Configure event registration

Status: Draft / unpublished / not implemented.
Owner: Dylan.
Parent epic: M3-DYLAN (local placeholder).

As an organizer, I want to set capacity and a registration window for a published event so students can reserve available places.

## Acceptance criteria

- [ ] Published-event eligibility is checked through HTTP; invalid or unpublished events are rejected.
- [ ] Capacity must be positive and opensAt must precede closesAt.
- [ ] Duplicate configuration returns 409.
- [ ] Unauthorized users cannot configure registration.
- [ ] The React setup form displays validation and dependency failures without reporting success.

Implementation tasks: [issue draft](../issues/us-reg-01.md).
