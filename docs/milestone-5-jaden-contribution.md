# Jaden — individual contribution

**Draft for Jaden to edit.** The work and PRs below come from the repository. The
hardest-problem, learned and next-time sentences are a starting point and must be
rewritten in Jaden's own words before the deck and Lea submission.

## Work items and PRs

| Work item | What | PR |
|---|---|---|
| Planning | Milestone 5 work split and owners (`docs/milestone-5-plan.md`) | commits on the milestone branch |
| M5-02 (#104) | Shared `Contracts` project and boundary tests | #114 |
| M5-05 (#107) | Configuration and secrets guide, committed-settings tests | #115 |
| M5-08 (#98) | Per-user profile picture upload limit (429 + Retry-After) | #115 |
| All clients | Venues, Feedback and Clubs/Events clients hosted under Aspire and Azure, with CORS for Clubs and Events | #125 |
| CI and submission | GitHub Actions pipeline, verification results, architecture rationale, demo script | #128 |

Earlier milestones: the Venues and Feedback services and their React clients, and the
Milestone 4 peer review.

## Paragraph 

In Milestone 5 I planned the work split, then I built the shared Contracts project, the
configuration and secrets setup, and the per-user upload limit for profile pictures.
I also got the Venues, Feedback and Clubs/Events clients hosted on Azure next to
Dylan's, and added the CI pipeline (I thought this part was done so I had to rush it). The hardest problem was that the three clients
only read their API addresses when they were built, but on Azure those addresses
only exist once the apps are running. I solved it (With AI) by giving each client a small
server that hands the browser its settings at runtime, following Dylan's client. I
learned how much of a distributed system is configuration: CORS origins, runtime
settings and per-environment secrets all have to line up before anything works. Next
time I would agree on one frontend approach and the hosting plan at the start, instead
of discovering late that only one of our four clients was deployed as I think that was one of our main issues throughout.

## For the slide

- Owned: #104, #107, #98; PRs #114, #115, #125, #128
- Built: Contracts, configuration/secrets, upload limit, multi-client hosting, CI
- Hardest problem: build-time vs runtime settings for the clients on Azure
- Learned: configuration and CORS are where distributed systems break
- Next time: settle the frontend and hosting plan first
