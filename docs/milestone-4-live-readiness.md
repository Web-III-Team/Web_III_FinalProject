# Profile live-readiness checkpoint — November 22, 2026

> **Current manual-test status (reported November 22):** Dylan confirms the two-browser behavior checklist passed: independent sign-ins, upload/replacement visibility, cross-user denial and isolated sign-out. The demo is **no longer skipped**. Storage mode, tested revision and screenshot artifacts were not supplied. See [human test record](milestone-4-human-demo-record.md). Earlier skipped/unexecuted statements below describe previous checkpoints only. The 16 automated database skips remain unchanged.

Owner: Dylan. Refs #36 #58. PR #83. Scope: read-only hosted readiness,
local API smoke checks and signed-out browser UI. No hosted schema/data changed.

## Observed configuration

- Existing local client configuration has nonempty public URL, publishable-key,
  public OAuth client ID and Registration/Attendance addresses. Values were not
  printed. Its ignored config was reused in this isolated checkout.
- Profile user-secrets file was absent at its declared UserSecretsId. The process
  environment did not supply Supabase__ServiceRoleKey, ConnectionStrings__ProfileDb
  or Supabase__Url. Thus real Profile persistence cannot be exercised here yet.
- Read-only connector lookup: Web3Proj was active/healthy. Metadata checks returned
  profile_table_exists=false and profile_bucket_exists=false. One application
  account exists; no account identity, password or session was retrieved.

## Executed checks

Ran the real Profile host in Development/in-memory mode with a process-only CORS
allowlist override for http://localhost:5175; ran the actual Vite client.

| Check | Actual result |
|---|---|
| GET /health | 200 |
| GET /swagger/index.html | 200 |
| Anonymous GET /profiles/{fictional-id} | 401 |
| Anonymous GET /profiles/{fictional-id}/picture | 401 |
| OPTIONS picture PUT with Origin localhost:5175 | 204 and Access-Control-Allow-Origin=http://localhost:5175 |
| OPTIONS from unlisted localhost:5999 | 204 with no Access-Control-Allow-Origin; browser permission not granted |
| Actual browser Profile tab while signed out | Sign-in controls visible; private upload/image controls absent |

[Signed-out UI screenshot](evidence/milestone-4/profile-signed-out.png).
This screenshot does not show an upload or a cross-device authenticated journey.
No identity credentials were entered or copied between devices. No test-token
issuer, browser bypass, sample login or live database fallback was introduced.

## Remaining prerequisites and ownership

Jaden/backend administrator must provision the reviewed profile schema and private
bucket using [Profile setup](../database/profile/README.md), and configure
ConnectionStrings:ProfileDb, Supabase:Url and Supabase:ServiceRoleKey using the
server's user-secrets/approved secret settings. Keep Profile:UseInMemory=false for
persistent-storage evidence and validate database TLS. Keep the allowed frontend
origin aligned with 5175; the backend default is currently 5177.

Dylan can then run [the two-browser procedure](milestone-4-cross-device-verification.md)
with independent sign-ins. Enter account credentials only in the local application's
sign-in UI; never paste credentials into chat or commit them. Any needed new test
account must be created through the authorized provider process, not by inventing
or resetting an existing user's password.

Unexecuted: authenticated upload/download, independent browser callback completion,
real object-storage/DB persistence, replacement across restart, cross-user live
checks, live sign-out isolation, production HTTPS/TLS. Task #58 and full #36
acceptance remain pending. Prior automated results remain 593 backend passed /
16 skipped and 35 client passed; no suite rerun for this evidence-only checkpoint.

Independent review and merge are still pending. Hosted readiness inspection is
not approval to apply schema, widen permissions or disclose privileged keys.

## Superseding hosted setup result — November 22

The Profile table/private bucket have now been provisioned and their permissions,
limits and SQL constraints verified. See [hosted verification](milestone-4-hosted-profile-verification.md).
The original missing-schema observation above is historical. Server secrets are
still unavailable, and the user directed skipping the remaining real sign-in/
two-browser demonstration if it could not be completed autonomously. That check
is skipped, not passed; no course requirement is waived by this record.
