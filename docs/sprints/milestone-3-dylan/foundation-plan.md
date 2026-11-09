# Foundation implementation plan — issue #17

Status: approved by Dylan in chat on November 4, 2026; implementation in progress. Owner: Dylan.
Work item: https://github.com/Web-III-Team/Web_III_FinalProject/issues/17

## Research findings

- Local feature branch contains planning commit 4aab956 on main commit 6fcaddb. No Registration or Attendance code exists locally.
- Remote Milestone3 is one commit ahead of main, adding four shared agents: domain-dev, data-persistence, testing and code-review. Our sprint drafts use the same filenames; integrating requires preserving both sets intentionally.
- Teammate issues identify Milestone3 as their integration target. Treat it as the proposed integration branch, pending confirmation; it currently contains no additional service implementation.
- The solution currently contains Feedback.Api and Feedback.Api.Tests only. Preserve them.
- Installed tools verified: .NET SDK 10.0.400, Node 24.13.0, npm 11.6.2. A new build/test baseline has not yet been run.
- PostgreSQL, identity-provider settings and external contracts have not been verified. Scaffolding can proceed without claiming these integrations work.

## Proposed implementation slices

### 1. Resolve shared agent filenames and integration base

Rename all six Dylan-specific agent files to registration-attendance-<role>.agent.md and update the sprint README references. Preserve their skill links. This avoids replacing team-wide agents with a two-service-only scope.

Record current user edits before any merge. Fetch Milestone3 and merge it into the existing feature branch, preserving the shared agents at their original paths and Dylan's agents at their new paths. Do not reset, force-push, overwrite unrelated edits, or change teammates' services. Review the resulting diff before coding. Future implementation commits reference #17.

### 2. Create backend and test project boundaries

For each ServiceName in Registration and Attendance, create:

- src/ServiceName.Domain/ServiceName.Domain.csproj: net10.0 class library, nullable enabled, no external packages or project references.
- src/ServiceName.Data/ServiceName.Data.csproj: net10.0 class library referencing only its Domain project; EF Core and PostgreSQL provider versions must be compatible and pinned.
- src/ServiceName.Api/ServiceName.Api.csproj: net10.0 web host referencing its Data and Domain projects.
- src/ServiceName.Api/Program.cs: minimal host with public GET /health returning a small status DTO; no business endpoints until their security policies are implemented.
- src/ServiceName.Api/Contracts/HealthResponse.cs: public response contract, not a domain entity.
- src/ServiceName.Api/appsettings.json: non-secret configuration placeholders; no production credentials.
- src/ServiceName.Api/Properties/launchSettings.json: independent local profiles, ports 5104 and 5105 respectively.
- tests/ServiceName.UnitTests/ServiceName.UnitTests.csproj: xUnit project referencing Domain; actual business tests arrive with business rules, not placeholder passing tests.
- tests/ServiceName.IntegrationTests/ServiceName.IntegrationTests.csproj: xUnit/WebApplicationFactory project referencing its API.
- tests/ServiceName.IntegrationTests/HealthEndpointTests.cs: verify anonymous health response and startup with the other service unavailable.

Update ClubEvents.slnx with all ten projects. Keep dependency direction Domain <- Data <- API, with no cross-service assembly references.

### 3. Establish persistence configuration

- src/Registration.Data/Context/RegistrationDbContext.cs and src/Attendance.Data/Context/AttendanceDbContext.cs: configure separate default schemas, registration and attendance, and assembly-based entity configurations.
- Each Data project: add a design-time factory for migration generation using environment-provided connection settings; do not commit connection credentials.
- Each API Program.cs: configure its own context/provider and schema-specific migration history table without connecting or migrating automatically at startup.
- Document required environment settings and fail clearly when a persistence operation lacks configuration. Health is process liveness, not proof of database readiness.
- Generate meaningful initial migrations with the first approved entity mappings in #21/#19. Do not create empty migrations merely to satisfy a checklist. The migration acceptance criterion in #17 remains open until those migrations exist and are verified against isolated PostgreSQL.

### 4. Create the two-service React foundation

Proposed client: src/ClubEvents.Client/, scoped to Dylan's views. Confirm no existing team client should be extended before creating it.

- package.json and lockfile, index.html, tsconfig files, vite.config.ts: React/TypeScript app with reproducible build scripts.
- src/main.tsx and src/App.tsx: small navigation shell for Registration and Attendance.
- src/api/http.ts: shared HTTP/error handling, configured API base URLs, no database access.
- src/features/registration/RegistrationPage.tsx and src/features/attendance/AttendancePage.tsx: show each service's health/loading/unavailable state; do not imply business workflows already exist.
- .env.example: public API URLs only. Login integration belongs to #18.
- Update root .gitignore for node_modules and client build output.

### 5. Validate and document

- Before changes, run the existing solution build/tests and record actual pass/fail/skip counts.
- After implementation, build the solution with zero warnings/errors and run all tests. Record empty unit-test scaffolds honestly; they do not provide business coverage.
- Launch each API separately while the other is stopped; verify /health and configured ports.
- Run the React production build and check both service status views, including one API being offline.
- Verify project dependencies, client HTTP isolation, and the diff for secrets and unintended changes.
- Add docs/sprints/milestone-3-dylan/foundation-validation.md with commands/results and outstanding PostgreSQL checks; update README.md with verified local startup instructions.

## Gates and limits

Gate 1: Dylan approved this plan in chat on November 4, 2026. Gate 2: pending local implementation verification. Gate 3: pending another teammate's PR approval.

Do not close #17 just because projects compile: contract review, real schema migrations, and relevant database evidence remain required. Registration behavior is #21/#22; Attendance behavior is #19/#20; authentication is #18.

Decisions needed later: Event Planning lookup contract; staff event ownership; actual permission claims from the provider; service-to-service authorization; Attendance read contract for Feedback; cancellation/check-in race semantics. These do not block project scaffolding, but do block dependent feature implementations.

