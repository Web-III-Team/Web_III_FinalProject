# Milestone 3 sprint draft — Dylan

Scope: Registration and Attendance only. Owner: Dylan.
Status: local planning mocks; no board items published, production implementation completed, or human approvals implied by these files.
Branch: `feature/milestone-3-layered-service-development`, created from local `main`.

## Epic M3-DYLAN (local placeholder)

Deliver two independently runnable, layered, secured services with connected React views and verified business rules. Felipe's and Jaden's services are external contract dependencies, not implementation scope. Shared frontend/auth work requires coordination.

## Draft backlog

| Order | Draft work item | User story | Owner |
|---|---|---|---|
| 1 | [Foundation](issues/m3-dylan-01-foundation.md) | Developer needs independent layered services | Dylan |
| 2 | [Security](issues/m3-dylan-02-security.md) | Users need sign-in and least-privilege access | Dylan |
| 3 | [Registration setup](issues/us-reg-01.md) | [US-REG-01](user-stories/us-reg-01.md) | Dylan |
| 4 | [Signup/cancel](issues/us-reg-02.md) | [US-REG-02](user-stories/us-reg-02.md) | Dylan |
| 5 | [Session management](issues/us-att-01.md) | [US-ATT-01](user-stories/us-att-01.md) | Dylan |
| 6 | [Check-in](issues/us-att-02.md) | [US-ATT-02](user-stories/us-att-02.md) | Dylan |

Each issue has 3–6 assigned technical tasks and draft estimates, not a delivery commitment. Publish the epic, stories and child tasks to the agreed board before production coding. Replace local IDs with real work-item links for commits/PRs; never reference placeholder IDs as live issues.

## Contracts and agents

Review [proposed contracts and unresolved decisions](contracts.md) at Gate 1. Sprint agents live in `.github/agents/`: domain-dev, data-persistence, api-service, frontend-dev, testing, and code-review. Each reads its corresponding `.github/skills/registration-attendance-*/SKILL.md`. Existing earlier agents and workflow files are preserved; explicitly select the sprint agents for this scope.

## Definition of done and submission evidence

- [ ] Reviewed work items, contracts and file-level plans before implementation.
- [ ] Acceptance criteria met across backend and frontend; no cross-service database access.
- [ ] Clean solution build with zero warnings/errors; unit/integration and security tests pass.
- [ ] PostgreSQL integration and concurrency verified; skipped checks clearly disclosed.
- [ ] React build and key success/error interactions verified.
- [ ] Local human diff/security review plus read-only agent review; critical findings resolved.
- [ ] Another teammate approves the PR; record name/date and evidence, never invented signoff.
- [ ] Contribution to the team's 2–3 page architecture/reflection report under Docs, including security flow, policy mapping, allocation and agent corrections.
- [ ] Repository, published board/export, implementation PRs, and milestone PR linked.

The assignment requires an Azure DevOps milestone PR targeting the integration branch, with work-item link, milestone title, change summary, validation and human signoff. Keep the milestone branch after merge and submit the PR link on Lea. GitHub tracking is allowed; GitHub-only PR submission needs instructor confirmation. This draft does not push, create external issues, or open a PR.
