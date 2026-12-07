# Dylan — individual contribution

Updated December 7, 2026. Technical work is grounded in merged issues/PRs and deployment evidence. The difficulty and next-time reflection come from Dylan's own statements in this session.

## Paragraph

My Milestone 5 work covered shared ServiceDefaults for all seven APIs (#103, PR #110), the Profile picture dimension fix (#97, PR #109), and Azure deployment and verification (#106, PRs #111 and #118–#127). With AI assistance, I configured production hosting, private settings, restricted PostgreSQL accounts with validated TLS, and deployed the team's four frontends and seven APIs. I used build results, automated tests and live checks to find and correct configuration and deployment problems, including CORS origins and the difference between a healthy container and a working database connection. I also verified private profile-picture upload and persistence after reloading the deployed app. Getting started was very difficult because I was learning new skills and trying to understand how to handle agents and workflows. I learned to work through small checkpoints and check the results before adding more work. Next time, I would start with one small task, learn the workflow, and check the result before adding more work. The team-reported rehearsal and external submission handoff are recorded separately from checks I observed directly.

## For the slide

- Owned work: #103 ServiceDefaults, #97 picture dimensions, #106 deployment and verification.
- Built and verified: production hosting, private configuration, restricted database connections, validated TLS and actual Azure checks.
- Challenge: learning new skills and how to handle agents and workflows while resolving deployment/configuration issues.
- Learned: work through small checkpoints and verify results before expanding the task.
- Next time: start with one small task, learn the workflow and check the result before adding more work.
- Evidence: [deployment runbook](milestone-5-azure-deploy.md), [all-client results](evidence/milestone-5/azure-all-clients-44ecb0a/README.md).

The external-review findings and merge-gate exception remain documented in the runbook. This paragraph does not claim a delivered presentation, completed signed-in rehearsal or confirmed Lea submission.
