# Azure Venues demo-room setup — December 7, 2026

Explicitly requested fictional demonstration data was inserted into the live Azure
Venues database. This is an operator action, not automatic startup seeding.

| ID | Name | Building | Capacity |
|---|---|---|---|
| aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa | Room 101 | Herzberg | 30 |
| bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbbb | Room 202 | Herzberg | 60 |
| cccccccc-cccc-4ccc-8ccc-cccccccccccc | Auditorium A | Stewart Hall | 200 |

## Passed checks

- Temporary operator tool compiled with zero warnings and errors.
- Connected from the existing Venues container using its own restricted
  `m5_venues_app` login and `venues` database.
- Connection required `SSL Mode=VerifyFull`; PostgreSQL confirmed TLS.
- Parameterized inserts used `ON CONFLICT DO NOTHING` in a transaction.
- First execution inserted 3 rows and verified their exact IDs and field values.
- Second execution inserted 0 rows and verified the same 3 rooms.
- Existing rows were preserved. No database permissions or firewall rules changed.
- Temporary operator files were removed from the container.
- Venues health endpoint returned HTTP 200.
- Existing-account sign-in succeeded in the deployed Venues frontend.

## Passed signed-in browser verification

The supplied account initially had no trusted role. The frontend correctly
displayed “Your account needs access.” Dylan then explicitly selected staff
access. Only that matching account's server-controlled app_metadata.user_role
was set to staff, preserving its other metadata, and the value was read back.

After signing out and signing in again, the deployed /rooms page showed the
staff role and all three rooms with the exact buildings and capacities above.
Booking links were present for each room. No booking was created or tested.

No credentials or session tokens are included in this evidence. These database
and account changes do not require an application redeployment. Existing tests
were not rerun because application code did not change.
