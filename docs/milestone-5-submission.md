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
| Individual contribution summaries | [Dylan](milestone-5-dylan-contribution.md), [Felipe](milestone-5-felipe-contribution.md), [Jaden](milestone-5-jaden-contribution.md); one slide each in the deck |

## Still needed from the team

Tick these off as they land. Each one is a file in this repository or a step before
the demo.

| Who | What | Where |
|---|---|---|
| Felipe | The deck (.pptx), with one slide per member | Add as `docs/presentation/milestone-5.pptx`; submit the same file on Lea |
| Felipe | Write his contribution paragraph and slide points | [milestone-5-felipe-contribution.md](milestone-5-felipe-contribution.md) (template) |
| Dylan | Update his contribution paragraph: it was written on December 4, before the deployment | [milestone-5-dylan-contribution.md](milestone-5-dylan-contribution.md) |
| Jaden | Rewrite his draft paragraph in his own words | [milestone-5-jaden-contribution.md](milestone-5-jaden-contribution.md) |
| Dylan | Redeploy so Felipe's email/password sign-in (#130) is live | Azure |
| Dylan, or anyone with Azure database access | Add the demo rooms to the Azure Venues database | The room `INSERT` at the end of `database/venues/schema.sql` |
| Staff account | Create the demo club with Felipe as organizer, plus a second club for the edge case | Clubs & Events client |
| Whoever owns Supabase | Give each demo account its role | [demo script, Accounts](milestone-5-demo-script.md#accounts) |
| Everyone | Rehearse on Azure and fill in the results | [demo script, Results from rehearsal](milestone-5-demo-script.md#results-from-rehearsal) |
| Anyone | Record the fallback video and note where it's stored | [demo script, Fallback recording](milestone-5-demo-script.md#fallback-recording) |
| Jaden | Submit on Lea: PR link, repo URL, .pptx, demo script, the three contribution paragraphs | Lea |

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
