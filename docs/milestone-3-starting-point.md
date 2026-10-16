# Milestone 3 — Team Starting Point

**Deadline:** November 5, 2026  
**Decisions recorded:** October 16, 2026  
**Project:** John Abbott Club Events

## Ownership

Assignments match `milestone-1-design.md`.

| Member | Services |
|---|---|
| Felipe | Club Registry + Event Planning |
| Jaden | Venue Booking + Event Feedback |
| Dylan | Registration + Attendance |

Each member owns the domain rules, persistence, API, corresponding frontend views, security policies, and tests for their services.

## Agreed technical direction

- **Frontend:** React web, following the teacher's updated requirement.
- **Authentication:** Supabase Auth with **both Google and Microsoft sign-in**.
- **Backend:** Six independently runnable .NET 10 Minimal APIs; separate `.Domain`, `.Data`, and `.Api` projects per service.
- **Persistence:** EF Core with Supabase PostgreSQL; service-owned schemas and restricted access.
- **Integration:** HTTP REST between services and from React; no cross-service database queries or foreign keys.
- **Security:** Each API validates access tokens and enforces documented permission policies; HTTPS and validated database TLS remain the design direction.
- **Collaboration:** GitHub repository, issues, project board, and pull requests.

## Effort and workflow

Initial planning target: **6–8 hours per member per week**, using AI proactively in small, reviewable steps. Reassess after completing one feature across database, API, frontend, security, and tests.

For each work item:

1. Define acceptance criteria and tasks; a human reviews the AI-generated plan.
2. Implement small changes with commits linked to the work item.
3. Run locally, inspect the diff, verify tests and edge cases, and check for secrets.
4. Run the read-only review agent and resolve critical findings.
5. Obtain approval from **another teammate** before merging; record human gate signoff in the PR.

## Starting state and proposed scope

The repository has a development-only Feedback summary demo with Swagger and tests. Live PostgreSQL verification is deferred; the other five services, EF Core integration, separate layer projects, React client, and authentication still need implementation.

**Proposed demo journey:** create club/organizer → create event → book room → publish → register student → check in → submit feedback → view summary.

Keep the initial UI simple: forms and lists, manual check-in, and a basic booking interface. These scope limits still need team agreement.

To balance workload, consider Felipe establishing the React/login foundation, Jaden establishing the EF Core/database pattern, and Dylan taking fewer shared setup tasks because Registration + Attendance is heavier. **These extra responsibilities are proposals, not confirmed assignments.**

## Next decisions

- Agree on minimum capabilities, acceptance criteria, and frontend views for each service.
- Agree on API contracts and student/organizer/staff permissions, including authenticated service-to-service calls.
- Assign Supabase and Google/Microsoft OAuth configuration responsibilities.
- Publish the work board, then schedule implementation, integration, and review checkpoints before November 5.
- Confirm with the instructor that **GitHub PR links are accepted**: the written assignment requests Azure DevOps PRs and a milestone PR link on Lea.

## Submission checklist

- Complete layered solution and connected React client; two runnable services per member.
- Published board with epics, work items, tasks, acceptance criteria, assignments, and completed states.
- At least two layer-specific agents and one testing/review skill under `.github/agents/` and `.github/skills/`.
- Authentication/authorization tests in every API; clean build and passing tests.
- Merged PRs with implementation plans, linked commits, agent review summaries, peer approvals, and human gate records.
- A 2–3 page architecture/reflection report under `Docs`, plus required repository, board, and PR links.
