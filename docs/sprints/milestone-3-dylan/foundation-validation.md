# Foundation validation — #17

Date: November 4, 2026 (America/Toronto). Scope: approved foundation plan only.

## Completed steps

- b04b500: recorded Gate 1 approval and namespaced Dylan's six agents.
- 3bae8e7: merged origin/Milestone3 without conflicts; preserved shared agents.
- fe042e8: six backend projects, four test projects, health endpoints, EF Core configuration and factories.
- 1e45864: local React/TypeScript navigation and service-status views.

## Actual verification

| Check | Result |
|---|---|
| Baseline dotnet build ClubEvents.slnx --no-restore | 0 warnings, 0 errors |
| Baseline dotnet test ClubEvents.slnx --no-build --no-restore | 36 passed, 0 failed, 4 existing PostgreSQL tests skipped |
| Final dotnet build ClubEvents.slnx | 0 warnings, 0 errors |
| Final dotnet test ClubEvents.slnx --no-build --no-restore | 52 passed, 0 failed, 4 existing PostgreSQL tests skipped |
| New Registration integration suite | 8 passed |
| New Attendance integration suite | 8 passed |
| New unit-test scaffolds | No tests discovered; no domain behavior exists yet |
| npm install | Lockfile generated; audit reported 0 vulnerabilities |
| npm run build | TypeScript check and Vite production build passed |
| Registration /health with Attendance stopped | 200; service Registration, status ok |
| Attendance /health with Registration stopped | 200; service Attendance, status ok |
| Browser navigation | Both views render and navigation switches service checks |
| Browser offline/recovery | Stopped service shows unavailable; retry after startup shows connected |
| Dependency inspection | Domain has no dependencies; Data references only its Domain; API references its Data/Domain; client uses HTTP |

The 16 new tests verify anonymous process health without a database, actionable missing-persistence configuration, allowed/disallowed CORS origins, owning schema and migration-history configuration. They do not verify PostgreSQL I/O, business rules or authentication.

The first sandboxed baseline build was terminated and a sandboxed local HTTP request was blocked. Approved reruns outside the sandbox passed. An initial foundation build exposed EF Core Relational version conflicts; explicitly pinning Relational 10.0.11 alongside Core/Design 10.0.11 resolved all build warnings. The PostgreSQL provider is 10.0.3. Sources checked: [provider release documentation](https://www.npgsql.org/efcore/release-notes/10.0.html), [Vite setup guide](https://vite.dev/guide/).

## Review and gates

Gate 1: Dylan explicitly approved the concrete foundation plan in chat. A read-only self-review of the implementation checked layering, HTTP isolation, configuration, tests and secrets; no blocking defect was identified for the foundation scope. Minor trailing whitespace in two test project files was corrected in the documentation/checkpoint step. No separate review agent or human peer review has been claimed.

Gate 2: Dylan's November 5 code review and ongoing app testing are recorded in [Gate 2 review](gate-2-review.md); this earlier foundation checkpoint did not itself include that later review. Gate 3 other-teammate PR approval: pending. No push or PR created by this implementation step.

## Outstanding work — keep #17 open

- Team contract and shared frontend coordination; published Projects board setup.
- Entity mappings and meaningful migrations with #21/#19; isolated PostgreSQL execution and permissions/TLS verification.
- Authentication, authorization, PKCE sign-in and token-policy tests in #18. Only intentionally public health endpoints exist now.
- Registration features #21/#22 and Attendance features #19/#20, including domain tests and real frontend workflows.
- HTTPS setup and identity-provider integration have not been tested.
- Mobile layout has responsive styling but has not been separately browser-tested.

Each completed implementation step is committed separately per Dylan's instruction. Pre-existing edits to frontend-developer.agent.md and untracked .vscode/, history/, and docs/github-mcp-setup.md remain outside these commits.
