# Dylan Milestone 4 consolidated status

> **Current manual-test status (reported November 22):** Dylan confirms the two-browser behavior checklist passed: independent sign-ins, upload/replacement visibility, cross-user denial and isolated sign-out. The demo is **no longer skipped**. Storage mode, tested revision and screenshot artifacts were not supplied. See [human test record](milestone-4-human-demo-record.md). Earlier skipped/unexecuted statements below describe previous checkpoints only. The 16 automated database skips remain unchanged.

Updated November 22, 2026. Branch: `codex/m4-dylan-security`.
This is the current status; earlier checkpoint reports remain dated evidence.

At Dylan's explicit request, PRs #83 and #84 were closed without merging.
Both authors' branch histories remain intact. Jaden's work through `b55b91e`
is integrated on this feature branch (merge `39398b2`); neither shared milestone
branch was updated. Closing a PR does not constitute review or merge approval.

## Delivered code and documents

- M4-03 #35: Profile tab in ClubEvents.Client, existing PKCE sign-in and local
  sign-out, bearer-based upload/download, blob lifecycle cleanup and safe errors.
- M4-04 #36: independent-token API journeys, replacement consistency, cross-user
  denial, invalid replacement and local logout isolation. Six journey/configuration
  cases now run in Profile.E2ETests. Real browser/storage evidence remains pending.
- M4-05 #37: threat model, configuration/secrets inventory and rotation guidance,
  mitigation-to-test mapping and reproducible manual procedures.
- M4-09 #78/#79: authentication rejection across current business routes, positive
  existing role tests, local secret-store identifiers and Event Planning forwarding.
- The Profile Development CORS allowlist now includes the actual existing client
  origin localhost:5175 while preserving localhost:5177. No process override is
  needed for the normal local profile client; deployment origins remain explicit.
- Jaden's latest Feedback verifier/contract tests and Venue auth/CORS hardening are
  included, preserving his commits. No claim is made that Dylan authored that work.

## Fresh combined validation

- .NET solution build: **0 warnings, 0 errors**.
- .NET tests: **692 passed, 0 failed, 16 skipped**. Skips remain the opt-in
  PostgreSQL cases: historical Feedback 4, Clubs 6, Events 6.
- Client production build: passed with existing >500 kB bundle warning.
- Client tests: **35 passed, 0 failed, 0 skipped** (5 Node + 30 Vitest).
- Added CORS checks against the real Profile host using shipped Development
  settings: 5175 and 5177 allowed; 5999 not allowed. The initial two failures were
  an assertion incorrectly treating `GET,PUT` as separate header values; the test
  now parses the comma-separated header and final cases all pass.
- Reviewed new diff and whitespace. No credentials or actual images added.

## What is not complete

The last actual hosted readiness inspection found no profile table/private bucket,
no local Profile server secrets, and no real authenticated cross-device evidence.
No new server credentials were acquired, no hosted schema or permissions changed,
and no live sign-in or durable upload was simulated. See
[live prerequisites](milestone-4-live-readiness.md) and
[the two-browser procedure](milestone-4-cross-device-verification.md).

Task #58 and final #36 acceptance therefore remain pending. Jaden/Felipe threat
model accuracy reviews, independent PR signoffs, Dylan's review of Felipe's work,
and final board/milestone submission evidence remain human/team responsibilities.
Do not close these gates based on local tests or closed PR status. All independent
coding checkpoints above are committed, but full milestone completion is not claimed.

## Latest hosted verification / user-directed deferral

[Hosted setup evidence](milestone-4-hosted-profile-verification.md) now confirms
the real Profile table, private bucket, RLS/browser-role restrictions and SQL
constraint round trips. The earlier missing table/bucket observation is superseded.
Server credentials and real authenticated browser/storage behavior remain unverified.
The user directed skipping that live demo if it could not be completed autonomously;
record it as skipped, not full #36/#58 completion. PRs #83 and #84 were reopened
and merged into feature/milestone-4-security at the user's clarified direction;
the earlier closed-without-merge status is historical.
