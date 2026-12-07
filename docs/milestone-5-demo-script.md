# Milestone 5 — Team demo script

About 6 minutes of the team's 15-minute slot, after 8–10 minutes of slides. The demo
runs against Azure from a browser, never localhost. Each member drives their own
segment and explains what happens on screen.

The segments form one journey across services: Felipe publishes an event, Jaden
signs up for it, Dylan checks him in, and Jaden leaves feedback that only works
because that attendance record exists. Each segment also shows one edge case.

## Live URLs

| Client | URL | Driven by |
|---|---|---|
| Clubs & Events | https://clubs-client.orangerock-10e38b5d.canadacentral.azurecontainerapps.io/ | Felipe |
| Registration, Attendance & Profile | https://client.orangerock-10e38b5d.canadacentral.azurecontainerapps.io/ | Dylan |
| Venues | https://venues-client.orangerock-10e38b5d.canadacentral.azurecontainerapps.io/ | Jaden |
| Feedback | https://feedback-client.orangerock-10e38b5d.canadacentral.azurecontainerapps.io/ | Jaden |

## Accounts

| Account | Role | Used for |
|---|---|---|
| Felipe | `organizer`, assigned as an organizer of the demo club | Event draft and publish |
| Dylan | `staff` | Registration setup and check-in |
| Jaden (student) | `student` | Registering in Dylan's client, leaving feedback |
| Jaden (venues) | `organizer` or `staff` | Booking a room. Students can view rooms but not book. |

Roles are set in Supabase as `app_metadata.user_role`. Sign out and back in after a
role change, because the role is only added to the token at sign-in.

## Before the class

- [ ] **Warm up the apps 5 minutes before presenting.** Open all four URLs. Idle apps
      scale to zero and take a few seconds to start.
- [ ] Each member signs in once with the accounts above to confirm their roles work.
- [ ] **A pre-seeded demo club** exists with Felipe assigned as an organizer, plus a
      second club he does not organize, for the edge case. Only staff can create clubs.
      Note both club IDs privately before the class.
- [x] **Rooms exist in the Azure Venues database.** Room 101 (30), Room 202 (60),
      and Auditorium A (200) were explicitly seeded on December 7. See
      [the setup receipt](evidence/milestone-5/azure-venues-demo-rooms.md).
      Signed-in staff access and all three room rows were verified in the deployed UI.
- [ ] The Clubs client signs in with email and password once PR #130 is deployed.
      Confirm the redeploy that includes #130 has happened.
- [ ] Have the two test images ready: `docs/demo/milestone-5/allowed-fictional-profile.png`
      and `docs/demo/milestone-5/reject-width-2049.png`.
- [ ] Close unrelated tabs and sign out of personal accounts. Never show passwords,
      tokens, browser storage, subscription IDs or real personal data.
- [ ] The fallback recording is on a second device (see the end of this page).

## Segments

### 1. Felipe: clubs and events (about 1.5 minutes)

| Step | Do | Expected result |
|---|---|---|
| 1 | Open the Clubs & Events client and sign in with email and password | Signed in as an organizer |
| 2 | Open the pre-seeded demo club by its ID | The club opens, with Felipe listed as an organizer |
| 3 | Create an event draft for that club | Draft saved. Events asked Clubs whether this organizer may run the club's events. |
| 4 | Publish the event, and copy its event ID for Dylan | Status shows published |
| Edge case | Create an event draft for the second club, which Felipe does not organize | Rejected. Events asked Clubs and was told this person can't organize for that club. Confirm the exact message in rehearsal. |

Say: "Events doesn't read the Clubs database. It asks Clubs over HTTP, using the shared contract in `src/Contracts`."

### 2. Dylan: registration, check-in and profile (about 2 minutes)

| Step | Do | Expected result |
|---|---|---|
| 1 | Open the main client and sign in with the staff account | Signed in; the Registration connection check shows Connected |
| 2 | Registration setup: paste Felipe's event ID, set the capacity and signup window, save | Saved. Registration checked with Events that the event is published. |
| 3 | Jaden, on his own laptop and account, opens this client, signs up for the event and reads out the registration ID | Jaden's registration is created. This also shows two people using the system at once. |
| 4 | Open a check-in session for the event and check in Jaden's registration ID | Checked in. Attendance confirmed the event with Events and the registration with Registration. Read out the attendance ID shown, for Jaden. |
| 5 | Profile: upload `allowed-fictional-profile.png` | The picture is saved and shown |
| Edge case | Upload `reject-width-2049.png` | Rejected: it is under 2 MB but wider than 2048 pixels. The previous picture stays. |

Say: "Profile pictures live in private storage and are streamed through the API, so there's never a public picture link."

### 3. Jaden: feedback and venues (about 1.5 minutes)

| Step | Do | Expected result |
|---|---|---|
| 1 | Open the Feedback client and sign in with the student account | Signed in |
| 2 | Submit a rating and comment with Felipe's event ID and your own attendance ID from Dylan's check-in | "Thanks for your feedback". Feedback asked Attendance whether this person really attended. |
| 3 | Open the event summary | The new rating is included. The summary is intentionally public. |
| Edge case 1 | Submit feedback with an attendance ID that belongs to another account (keep one from rehearsal) | Rejected (403): you can only leave feedback for your own attendance |
| 4 | Open the Venues client and sign in with the organizer or staff account. Pick a room and book a time slot. | The booking is created and shown |
| Edge case 2 | Book the same room for an overlapping time | Rejected (409): the room is already booked for this time |

Say: "Each service enforces its own rules: only Feedback decides who may rate, and only Venues decides whether a room is free."

### 4. Dylan: health and Azure resources (about 30 seconds)

| Step | Do | Expected result |
|---|---|---|
| 1 | Open `https://registration.orangerock-10e38b5d.canadacentral.azurecontainerapps.io/health` | `{"service":"Registration","status":"ok"}` |
| 2 | In the Azure Portal, open resource group `rg-webiii-m5` | Eleven Container Apps, the container registry, the PostgreSQL server and the environment. Hide the subscription ID before sharing the screen. |

Say: "Health checks show each container is up. They don't prove the database is reachable; we checked that separately."

## Results from rehearsal

Dylan reported on December 7 that the team completed its signed-in Azure cross-service rehearsal. This is a team-provided confirmation, not an independently observed rerun in this session. Detailed per-step logs/screenshots were not supplied here.

| Scope | Date reported | Reporter | Result provenance |
|---|---|---|---|
| Team Azure cross-service rehearsal | 2026-12-07 | Dylan, reporting for the team | Reported complete; independent deployment/Profile evidence is linked separately |

## Fallback recording

- Record one full successful run of segments 1–4 against Azure, from the URLs above.
- Keep a copy off the demo machine. Dylan says submission materials are held externally and do not need to be in GitHub. No recording path was supplied to this session; retain the actual location in the team's external handoff if recorded.
- If the live demo fails (network, quota, subscription), play the recording and say
  clearly that this part is the fallback.
- A recording of localhost does not count as Azure evidence.

## After the class

Tear down Azure unless the instructor asks to keep it:
`az group delete --name rg-webiii-m5`. See
[the deployment runbook](milestone-5-azure-deploy.md#teardown).
