# Milestone 5 — Submission

Everything the Lea submission asks for, in one place. Repository:
https://github.com/Web-III-Team/Web_III_FinalProject, branch
`feature/milestone-5-aspire-azure` (kept after merge).

The team uses GitHub instead of Azure DevOps. Dylan confirmed on December 7 that the instructor accepted a GitHub PR link for this submission.

| Deliverable | Where |
|---|---|
| PR for `feature/milestone-5-aspire-azure` | https://github.com/Web-III-Team/Web_III_FinalProject/pull/129 |
| Split solution, AppHost, ServiceDefaults, container and deployment configuration | `src/` (one Domain/Data/Api per service), [`src/AppHost`](../src/AppHost/Program.cs), [`src/ServiceDefaults`](../src/ServiceDefaults/Extensions.cs), [`src/Contracts`](../src/Contracts) |
| Startup documentation | [README quick start](../README.md#milestone-5-quick-start), [configuration guide](configuration.md), [deployment runbook](milestone-5-azure-deploy.md) |
| Architecture diagram and boundary rationale | [architecture.md](architecture.md) |
| Azure evidence: public URLs, deployment output, resource inventory, teardown note | [all-client deployment evidence](evidence/milestone-5/azure-submission-7f5ee76/README.md), [teardown](milestone-5-azure-deploy.md#teardown) |
| Test and CI results: build, test, `aspire run`, post-deployment smoke check | [verification results](milestone-5-verification.md) |
| Presentation (.pptx) | Team-held externally, per Dylan. No repository copy is required by the latest team instruction. Submit the actual deck on Lea before class. |
| Demo script and recording information | [demo script](milestone-5-demo-script.md); supporting files remain with the team. No recording path was provided to this session. |
| Individual contribution summaries | [Dylan](milestone-5-dylan-contribution.md), [Felipe](milestone-5-felipe-contribution.md), [Jaden](milestone-5-jaden-contribution.md); one slide each in the deck |

## Individual contribution paragraphs

Each member owns the wording of their experience. Dylan's paragraph is updated from his supplied reflection; Felipe's is reproduced from his merged contribution file (#131); Jaden's existing draft is reproduced without inventing confirmation of his personal experience.

### Dylan — ServiceDefaults, Profile and deployment

My Milestone 5 work covered shared ServiceDefaults for all seven APIs (#103, PR #110), the Profile picture dimension fix (#97, PR #109), and Azure deployment and verification (#106, PRs #111 and #118–#127). With AI assistance, I configured production hosting, private settings, restricted PostgreSQL accounts with validated TLS, and deployed the team's four frontends and seven APIs. I used build results, automated tests and live checks to find and correct configuration and deployment problems, including CORS origins and the difference between a healthy container and a working database connection. I also verified private profile-picture upload and persistence after reloading the deployed app. Getting started was very difficult because I was learning new skills and trying to understand how to handle agents and workflows. I learned to work through small checkpoints and check the results before adding more work. Next time, I would start with one small task, learn the workflow, and check the result before adding more work. The team-reported rehearsal and external submission handoff are recorded separately from checks I observed directly.

### Felipe — #105 AppHost and #108 README/architecture

I built the Aspire AppHost so we could start the React client, all seven APIs, and a separate PostgreSQL container for each API from one place. I also drafted the README and architecture guide and added the steps for running the project locally. The hardest part was getting the APIs to wait for their database schemas, so I made them wait for database setup to finish before starting. I checked that all seven APIs reported healthy and that a Venues record survived an AppHost restart. That taught me to check whether a dependency is ready to use, even when its container is already running. Next time, I’d add a smoke test with fresh database volumes earlier so we can catch startup issues sooner.

### Jaden — existing contribution draft

In Milestone 5 I planned the work split, then I built the shared Contracts project, the configuration and secrets setup, and the per-user upload limit for profile pictures. I also got the Venues, Feedback and Clubs/Events clients hosted on Azure next to Dylan's, and added the CI pipeline (I thought this part was done so I had to rush it). The hardest problem was that the three clients only read their API addresses when they were built, but on Azure those addresses only exist once the apps are running. I solved it (With AI) by giving each client a small server that hands the browser its settings at runtime, following Dylan's client. I learned how much of a distributed system is configuration: CORS origins, runtime settings and per-environment secrets all have to line up before anything works. Next time I would agree on one frontend approach and the hosting plan at the start, instead of discovering late that only one of our four clients was deployed as I think that was one of our main issues throughout.

Jaden's paragraph comes from his existing contribution file, which still labels its wording a draft. The separate files retain provenance, issue/PR references and slide points.

## Completion status and external handoff

Directly verified repository/deployment checks are distinguished from team-provided confirmations. External submission files do not need to be copied into GitHub under Dylan's latest instruction.

| Who | What | Where |
|---|---|---|
| Team | Presentation and contribution slides are held externally, per Dylan | Submit the actual team deck on Lea before class; no replacement deck created here |
| Felipe | Contribution paragraph and slide points are present; include his slide in the actual deck | [milestone-5-felipe-contribution.md](milestone-5-felipe-contribution.md), merged #131 |
| Dylan | Contribution paragraph updated December 7 and included above; include his slide in the deck | [milestone-5-dylan-contribution.md](milestone-5-dylan-contribution.md) |
| Jaden | Existing contribution paragraph included above | Original wording and provenance retained in [his contribution file](milestone-5-jaden-contribution.md) |
| Dylan | Redeployment completed December 7, including #130 | [Current deployment and CI evidence](evidence/milestone-5/azure-submission-7f5ee76/README.md) |
| Team | Demo rooms, clubs and account-role preparation remain team-owned | Covered by the reported rehearsal; no new seed or account changes in this session. [Accounts](milestone-5-demo-script.md#accounts) |
| Everyone | Azure cross-service rehearsal reported complete by Dylan on December 7 | Team confirmation below; no invented per-step test log |
| Team | Supporting submission files remain external | No recording path or off-machine copy independently checked in this session |
| Jaden | Submit on Lea: PR link, repo URL, .pptx, demo script, the three contribution paragraphs | Lea |

## Repository completion check — December 7

- Submission PR #129 targets the usual integration branch (feature/milestone-4-security); its feature-branch head includes these updates. It remains the PR link to submit.
- Split service solution, AppHost, ServiceDefaults, Contracts, startup instructions, architecture diagram and boundary rationale are present.
- Actual Azure URLs, eleven ready revisions/images, redacted full command output and teardown guidance are published.
- All five CI jobs passed on deployed source 7f5ee76. Fresh public checks: 85 smoke and 15 separate overlapping health checks, zero failures/skips. Existing local Aspire dashboard evidence is linked in verification results.
- All three contribution paragraphs are included above. Presentation/slides and supporting files stay external as instructed.
- The cross-service rehearsal and instructor acceptance are recorded as Dylan's confirmations. Actual Lea upload and delivery timing are team actions, not verified by this repository task.

## Live application

| Frontend | URL |
|---|---|
| Registration, Attendance & Profile | https://client.orangerock-10e38b5d.canadacentral.azurecontainerapps.io/ |
| Clubs & Events | https://clubs-client.orangerock-10e38b5d.canadacentral.azurecontainerapps.io/ |
| Venues | https://venues-client.orangerock-10e38b5d.canadacentral.azurecontainerapps.io/ |
| Feedback | https://feedback-client.orangerock-10e38b5d.canadacentral.azurecontainerapps.io/ |

## Review notes

- Every Milestone 5 work item has an issue and a linked PR. Dylan's Azure deployment
  PRs (#118–#123, #126, #127) were merged without a second member's approval; this is
  recorded in [the handoff](milestone-5-dylan-handoff.md) rather than presented as
  reviewed.
- Signed-in journeys on Azure are run by hand during rehearsal and recorded in the
  demo script; the automated checks cover the deployment and anonymous access.
- Azure is torn down after grading unless the instructor asks to keep it.

## Team-reported rehearsal and remaining external actions

On December 7, Dylan reported that the team completed its signed-in Azure cross-service rehearsal and that the instructor accepted GitHub instead of Azure DevOps. These are user-provided confirmations; this session did not independently repeat the full rehearsal or receive per-step screenshots/results. The independently observed deployment/Profile checks remain linked separately.

Dylan later clarified that the submission materials already exist and do not need to be in GitHub. They remain team-held external materials; no file paths, recording or off-machine copy were independently inspected here. Lea upload, before-class timing and final presentation delivery remain external actions and are not claimed complete by repository changes.
