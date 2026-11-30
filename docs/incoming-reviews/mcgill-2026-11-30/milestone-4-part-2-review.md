# Milestone 4 Part 2 — McGillPortal review of Web-III-Team

Review date: 2026-11-30 . Technical review complete. Work items are finished drafts and are not filed. Second-teammate confirmation, owning-team tracker work, PR review and course submission remain pending.

## Target and provenance

- Reviewing team: McGillPortal. Reviewing member: @kaluawa-a. AI assistance: GitHub Copilot, read-only against the reviewed repository.
- Reviewed team: Web-III-Team. Repository: https://github.com/Web-III-Team/Web_III_FinalProject
- Reviewed branch: `feature/milestone-4-security`, exact SHA `9750ecbd01b448759af78c6f7d2da6cce9653cbf` (latest commit: merge of PR #95, `codex/m4-09-7-events-authentication`).
- Local source: separate clone at `C:/Users/owagb/source/repos/Web_III_M4_Demo`. `git status` is clean after all commands; no external commits, pushes, patches or PRs. A second local checkout, `Web_III_FinalProject` on `testing_amara` at `6fcaddb`, is a different branch and was not the reviewed target.
- Our integration repository: `McGillPortal_ProjWeb3`. Our branch: `feature/milestone-4-part-2-review` (not yet created; keep it after merge).

## Procedure and scope

Read the supplied startup instructions, `docs/threat-model.md`, `docs/security-audit.md` and `docs/evidence/milestone-4/README.md` before the code. Then inspected Profile.Api authentication, the `ProfileOwner` policy, upload and download endpoints, the image validator, storage and configuration, the other APIs' authentication wiring, the Profile tests, and `.github` agents and skills. Existing issues were searched with `gh issue list`. The AI verification here is not human approval.

## Reproduced validation

SDK 10.0.400, Node v25.4.0, Windows PowerShell. [Raw evidence and commands](evidence/milestone-4-part-2/README.md).

| Check | Result |
|---|---|
| dotnet restore ClubEvents.slnx | Passed |
| dotnet build ClubEvents.slnx --no-incremental --no-restore | Passed: 0 warnings, 0 errors |
| dotnet test ClubEvents.slnx --no-build, TRX logger | Passed: 769 passed, 0 failed, 16 skipped (Feedback.Api.Tests 4, Clubs.Integration 6, Events.Integration 6) |
| Profile suites (integration 58, unit 50, E2E 6) | 114 passed, 0 failed, 0 skipped |
| Client (`src/ClubEvents.Client`): npm ci, npm test, npm run build | 0 vulnerabilities; vitest 30/30 plus node tests passed; build succeeded (chunk-size warning only) |
| Real two-browser Supabase sign-in and picture journey | **Unexecuted**: needs their Supabase URL and keys, OAuth client and registered test accounts |
| Production TLS and deployed permissions | Unexecuted |

Their evidence README is captured at `83792fd` with 692 passed and 16 skipped. That is historical, not the result at this SHA. Their manual two-browser result is attributed to their team and was not repeated. In-memory tests do not demonstrate persistent cross-device storage. No project was changed to make anything run.

## Findings and work-item disposition

All four are evidence-backed drafts. **Confirmed so far by the reviewer only**; second-teammate confirmation is pending. Nothing is filed and no owner is assigned. [Finished work-item drafts](milestone-4-webiii-work-items.md).

| ID | Severity / area | Finding | Evidence | Disposition |
|---|---|---|---|---|
| F1 | P2 / profile picture | Add an image dimension cap and upload rate limit | `ProfileImageValidator.cs` `ReadPng`/`ReadJpeg` only reject zero dimensions; no `RateLimit`/`AddRateLimiter` in `src`; threat-model row T14 | Draft, owner-team fix pending |
| F2 | P2 / agent guidance (docs) | Update the threat model to match the implemented Profile backend | `docs/threat-model.md` ~L25-26 says not implemented; rows T03/T06/T07/T08/T14 pending; Profile.Api and 114 tests exist | Draft, owner-team fix pending |
| F3 | P2 or P3 / tests (evidence) | Refresh Milestone 4 evidence for the reviewed commit | Evidence README at `83792fd`, 692 tests; this run 769 passed/16 skipped; live-demo record lacks storage mode and screenshots | Draft, owner-team fix pending |
| F4 | P2 / agent guidance | Add ownership and upload checks to review and testing guidance | `code-review.agent.md` authorization checklist, `testing.agent.md` ~L38-42, `skills/testing.md` ~L18-21 | Draft, recommendation only |

Existing-item search: `gh issue list --state all` returned 40 issues (#1-#81 range). Open items #1, #3, #4, #16-#29 are Milestone 3 work; none cover F1-F4. The search used the public GitHub issue list, not a project-board query.

## Areas checked and limits

- Authentication: Profile, Feedback, Venues, Clubs and Events validate signature, issuer, audience and lifetime, require expiry and an HTTPS authority, and fail closed when unconfigured. Tests cover no token, malformed, expired, wrong issuer, wrong audience, untrusted key and unsigned token.
- Authorization: `ProfileOwner` compares the token `sub` to the route GUID and returns 403; the fallback policy requires an authenticated valid `sub`. Tests cover another user's read and replace with the picture unchanged, and a staff role giving no override. Clubs and Events attach an explicit policy to every route (grep confirmed); `docs/security-audit.md` matches.
- Secrets and configuration: tracked `appsettings.json` values are blank; the Development file has only a public Supabase project URL and in-memory mode, which Profile.Api limits to Development/Testing. A pattern scan found no keys, passwords or connection strings. This is not a forensic complete-history audit.
- Profile picture: 2 MB limit with request overhead, 413 on oversize, JPEG/PNG magic-byte and header validation, server-generated storage keys, `private, no-store` and `nosniff` on reads, only an API route in the profile response, and tests for failed upload or save leaving the profile unchanged. F1 covers the gaps.
- Layering: `Profile.Domain.csproj` has no package references and no EF/ASP.NET usings; Data references Domain; Api references both.
- Guidance: reviewed 16 agents and 12 skills. The review agent is read-only, the testing agent does not edit `src/`, and API and frontend agents are limited to their layers. Only F4 is confirmed. Their files remain unchanged.

## Considered and rejected candidates

| Candidate | Decision and reason |
|---|---|
| Missing JWT signature, issuer, audience or expiry checks | Rejected: explicit validation and negative tests exist |
| Cross-user picture access | Rejected: owner policy, 403 and tests exist |
| Clubs/Events lack a fallback authorization policy | Rejected: every route has an explicit named policy |
| Domain referencing EF Core or ASP.NET Core | Rejected: no references |
| Committed secrets | Rejected: none found in tracked non-doc files |
| In-memory storage reachable in production | Rejected: gated to Development/Testing, no fallback on database failure |
| Duplicate agent pairs (`api-developer`/`api-service`, `frontend-dev`/`frontend-developer`) | Not filed: overlap, not a contradiction |
| Client token handling | Not reviewed in depth; no leak demonstrated. Listed as a limit |

## Our guidance changes and review gates

No change was made to our own skills or agents in this pass. Candidate for a later change: our review checklist should require an image dimension and rate-limit check on any upload (from F1), and an ownership test check (from F4). If made, commit them on `feature/milestone-4-part-2-review` and keep them general, without the other team's names or routes.

The agent drafted candidates; the reviewer verified each against files and command output. Human confirmer so far: @kaluawa-a. A second teammate's confirmation is still needed. This is not a claim that any teammate independently reran the checks.
