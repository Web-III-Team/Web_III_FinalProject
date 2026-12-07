# Dylan — Milestone 5 demo segment and rehearsal

Prepared 2026-12-04. **Script only, not an executed rehearsal or Azure evidence.** Target 2 minutes within the team's 5–7 minute live demo. Each teammate drives their own segment. Use Azure HTTPS URLs; localhost is preparation only.

## Preconditions and values to record after actual deployment

- Different-member reviews completed and relevant PRs merged: #109/#110/#111, plus required team AppHost/configuration/security work. Use actual deployed source SHA, not a branch label.
- Real deployed client/public API URLs and the reviewed ingress inventory, actual healthy resources and image inventory captured. Internal APIs stay internal; use separate authorized operator checks for their health.
- An isolated test account with required roles provisioned privately. Sign in without showing the password, token, browser storage, subscription identifiers or personal data. Close unrelated tabs.
- A real published test event from the deployed Events service and its Registration/Attendance setup, if demonstrating that cross-service path. Record the real event ID privately in the rehearsal sheet; do not invent an event or bypass lookup rules.
- Fictional upload files: docs/demo/milestone-5/allowed-fictional-profile.png and reject-width-2049.png. The latter should be rejected only when the deployed revision contains PR #109.
- Run the actual public smoke verifier with a real manifest and new evidence filename. This covers host probes only. Full account/registration/picture checks below are manual and distinct.

## On-screen sequence (about 2 minutes)

| Time | Drive | What to say / verify |
|---|---|---|
| 0:00–0:20 | Open the deployed client HTTPS URL and sign in to the test account | "These are independently running APIs. The AppHost composes them; ServiceDefaults shares telemetry, discovery setup and health conventions." Keep credentials off screen |
| 0:20–0:55 | If the team has rehearsed this route, register for the deployed published test event; show the resulting Registration state | "Registration checks Events over HTTP using the configured service boundary." Record actual outcome; do not describe this path as verified until it has run successfully in Azure. Coordinate with Felipe/Jaden's preceding event setup |
| 0:55–1:20 | Open Profile and upload allowed-fictional-profile.png; show the saved picture | "Profile validates input before storage and enforces account ownership." Show only fictional data |
| 1:20–1:45 | Upload reject-width-2049.png, then show the prior image remains | "The file is under 2 MB but its width exceeds 2048. The expected result is a client validation error and an unchanged picture." Capture actual status/message separately; do not claim success if the deployment has not included the fix |
| 1:45–2:00 | Open the actual public /health and /alive API URLs | "These are minimal host probes, not proof the database or every business path is healthy." Hand back to the teammate showing the redacted Azure resource/image inventory |

If only one team member can run this sequence, the rehearsal requirement is not met. Each member must practice their own segment and be able to explain the deployed topology and dependencies. A separately authenticated second browser and persistence-after-restart check are useful security evidence but require additional rehearsal time; do not silently substitute in-memory/local behavior.

## Rehearsal record — currently unexecuted

Fill in actual operator/date, deployed SHA, client/API URLs, resource group/region (once agreed), account alias without credentials, event fixture identity, each observed result/status, total segment time and screenshot/recording paths. Failure is recorded as failure, not omitted. No field is filled from assumptions.

Current status: no deployed URLs, event fixture, screenshots, Azure recording or actual run supplied. Team resource group/region not agreed. AppHost/configuration remain dependencies. Rehearsal duration and outcomes are unknown.

## Fallback and cleanup

Record a short successful Azure run after deployment, store it on a second device and document its path. If live service access fails, explicitly identify the recording as fallback. A localhost recording is not Azure deployment evidence. Stop exposing credentials/screens immediately if sensitive values appear. After the class/demo, follow the reviewed scoped teardown instructions for the agreed disposable resource group; do not run an unscoped deletion.
