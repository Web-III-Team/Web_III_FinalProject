# Milestone 3 sprint draft — Dylan

Scope: Registration and Attendance only. Owner: Dylan.
Status: published GitHub issue backlog and implemented local service flows. Dylan's [Gate 2 review](gate-2-review.md) is recorded; live integration and formal teammate PR-approval evidence remain pending. Dylan reports broad team security review; see [the attestation and merge exception](../../milestone-3-team-review.md). See [published issue index](published-backlog.md). GitHub Projects board setup is still outstanding.
Branch: `feature/milestone-3-layered-service-development`, created from local `main`.

## Epic M3-DYLAN — GitHub #16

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

Each issue has 3–6 assigned technical tasks and draft estimates, not a delivery commitment. The epic and six work items are published; 31 technical tasks are checklists within those work items, not separate child issues. Use real issue numbers in commits/PRs. Add these issues to the agreed Projects board before production coding.

## Contracts and agents

Review [proposed contracts and unresolved decisions](contracts.md) at Gate 1. Sprint agents live in `.github/agents/`: registration-attendance-domain-dev, registration-attendance-data-persistence, registration-attendance-api-service, registration-attendance-frontend-dev, registration-attendance-testing, and registration-attendance-code-review. Each reads its corresponding `.github/skills/registration-attendance-*/SKILL.md`. Existing earlier agents and workflow files are preserved; explicitly select the sprint agents for this scope.

## Definition of done and submission evidence

- [ ] Reviewed work items, contracts and file-level plans before implementation.
- [ ] Acceptance criteria met across backend and frontend; no cross-service database access.
- [ ] Clean solution build with zero warnings/errors; unit/integration and security tests pass.
- [ ] PostgreSQL integration and concurrency verified; skipped checks clearly disclosed.
- [ ] React build and key success/error interactions verified.
- [ ] Local human diff/security review plus read-only agent review; critical findings resolved.
- [ ] Another teammate approves the PR; record name/date and evidence, never invented signoff.
- [x] Team architecture/reflection report completed with all three owners; see [report](../../architecture-reflection.md).
- [ ] Repository, published board/export, implementation PRs, and milestone PR linked.

The assignment requires an Azure DevOps milestone PR targeting the integration branch, with work-item link, milestone title, change summary, validation and human signoff. Keep the milestone branch after merge and submit the PR link on Lea. GitHub tracking is allowed; GitHub-only PR submission needs instructor confirmation. Publication is recorded in published-backlog.md. Implementation PR #30 merged; #31 was closed as redundant. The November 9 integration was pushed directly to Milestone3; the review record documents that process deviation.
