# Registration setup checkpoint — #21

Implemented domain capacity/window rules, EF Core schema and unique event key,
repositories, Event Planning HTTP publication check, protected setup/read API,
React organizer form, and domain/integration tests. The service returns 503 and
saves nothing when Event Planning is not configured or unavailable; unpublished
events cannot be configured. Development uses an in-memory repository; the EF
migration is generated but has not been applied to hosted PostgreSQL because a
server-only database connection has not been configured.

Set `EventPlanning__BaseUrl` to Felipe's confirmed Event Planning API base URL
when available. The contract used here is GET `/events/{eventId}` returning
`id` and `status: published`. Verify that live contract with Felipe before
claiming end-to-end compatibility. The setup route requires
`registration.manage`; the read route requires `registration.read`.

Validation: Registration.Domain two tests passed; Registration.IntegrationTests
39 passed. Registration.Api build succeeded with zero warnings/errors; React
production build succeeded. A full solution build was stopped after hanging;
therefore it is not claimed as a passing gate. Live browser authorization,
database migration, and human/peer reviews remain pending.
