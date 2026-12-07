# Milestone 5 — Submission

Everything the Lea submission asks for, in one place. Repository:
https://github.com/Web-III-Team/Web_III_FinalProject, branch
`feature/milestone-5-aspire-azure` (kept after merge).

The team uses GitHub instead of Azure DevOps, as in earlier milestones, so the PR
link below is a GitHub pull request.

| Deliverable | Where |
|---|---|
| PR for `feature/milestone-5-aspire-azure` | https://github.com/Web-III-Team/Web_III_FinalProject/pull/129 |
| Split solution, AppHost, ServiceDefaults, container and deployment configuration | `src/` (one Domain/Data/Api per service), [`src/AppHost`](../src/AppHost/Program.cs), [`src/ServiceDefaults`](../src/ServiceDefaults/Extensions.cs), [`src/Contracts`](../src/Contracts) |
| Startup documentation | [README quick start](../README.md#milestone-5-quick-start), [configuration guide](configuration.md), [deployment runbook](milestone-5-azure-deploy.md) |
| Architecture diagram and boundary rationale | [architecture.md](architecture.md) |
| Azure evidence: public URLs, deployment output, resource inventory, teardown note | [all-client deployment evidence](evidence/milestone-5/azure-all-clients-44ecb0a/README.md), [teardown](milestone-5-azure-deploy.md#teardown) |
| Test and CI results: build, test, `aspire run`, post-deployment smoke check | [verification results](milestone-5-verification.md) |
| Presentation (.pptx) | `docs/presentation/milestone-5.pptx` (_to be added by Felipe_; the same file goes on Lea) |
| Demo script and fallback recording path | [demo script](milestone-5-demo-script.md); recording path is recorded at the end of it |
| Individual contribution summaries | [Dylan](milestone-5-dylan-contribution.md), [Jaden](milestone-5-jaden-contribution.md), Felipe (_to be added_); one slide each in the deck |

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
