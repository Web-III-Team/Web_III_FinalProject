# Hosted Profile verification checkpoint

> **Current manual-test status (reported November 22):** Dylan confirms the two-browser behavior checklist passed: independent sign-ins, upload/replacement visibility, cross-user denial and isolated sign-out. The demo is **no longer skipped**. Storage mode, tested revision and screenshot artifacts were not supplied. See [human test record](milestone-4-human-demo-record.md). Earlier skipped/unexecuted statements below describe previous checkpoints only. The 16 automated database skips remain unchanged.

Recorded November 22, 2026 (America/Toronto). Owner: Dylan. Refs #36 #58 #37.
Project: Web3Proj, ref jzshpulziyufhaindhhg. No credentials included.

## Hosted setup completed

After inspecting the project and confirming the Profile table/bucket were absent,
applied the reviewed `database/profile/schema.sql` through the connected Supabase
migration tool, migration name `milestone_4_profile_private_storage`. It creates
only the owned profile table and private profile-pictures bucket; no user accounts,
passwords, images or application rows were provisioned.

Verification returned:

- profile.profiles exists, RLS enabled, initial row count zero.
- service_role_all_profiles policy exists for service_role, command ALL.
- anon SELECT, authenticated SELECT and authenticated INSERT privileges: false.
- profile-pictures exists and is private; max file size 2,097,152 bytes;
  allowed types image/jpeg and image/png.

Ran [verify-schema.sql](../database/profile/verify-schema.sql) against the real
PostgreSQL database through the connector. A fictional row was inserted/read/
updated to check valid 1-byte and exactly-2-MB metadata. Updates with size 0,
2 MB plus one byte, SVG type and inconsistent nullable picture fields raised
constraint violations. Each rejected update preserved the row. The entire
transaction rolled back; no fixture row remains. This checks database metadata
and constraints, not actual image bytes or the API's EF connection.

## Checks not performed

The available connector cannot provide the private Profile Storage key, database
password or an account password. Profile server user-secrets were still absent.
Dylan replied “skip it or do it yourself if possivvle” when asked to configure
secrets and sign into the browser. Consequently the live authenticated two-browser
journey is **skipped at the user's direction**, not passed or waived by the course.
Task #58 and complete real-storage acceptance for #36 remain unverified.

No authentication bypass, copied device token, password reset, public bucket or
fake persistent success was introduced. Storage REST upload/download, application
DB TLS and API persistence are not verified by successful SQL connector access.
The existing 16 skipped database tests belong to other suites and were not made
passing by this provisioning step.

## Security advisor result

Post-migration security advisor returned one project-level warning: **Leaked
Password Protection Disabled**. No Profile-table RLS warning was returned.
The administrator should assess availability/plan requirements and enable the
provider control if appropriate; it was not changed by this checkpoint.
[Provider remediation](https://supabase.com/docs/guides/auth/password-security#password-strength-and-leaked-password-protection).

## Current disposition

Dylan's application code, offline security/client/journey tests and threat-model
work are complete and merged through #83; Jaden's code through #84. Last combined
code validation: build 0 warnings/errors, 692 backend passed / 16 skipped, 35 client
passed. This checkpoint changed setup evidence and a verification SQL script;
application tests were not rerun because application source did not change.

Actual teammate security/accuracy reviews and Dylan's review of Felipe's work are
still human responsibilities, not invented signoffs. The full milestone must
retain the skipped live-demo limitation in its final PR/submission.
