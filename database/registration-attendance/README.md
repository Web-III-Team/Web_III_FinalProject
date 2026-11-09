# Registration and Attendance Supabase Auth setup

Project: Web3 / Web3Proj (`jzshpulziyufhaindhhg`).

`auth-hook.sql` is Auth infrastructure, applied as hosted migration
`registration_attendance_auth_hook`. Business tables remain owned by each
service's EF Core migrations; this script creates no business tables.

The hook copies recognized `app_metadata.user_role` values to the top-level
`user_role` claim. Only an administrator should assign this metadata. Accepted
roles: `student`, `organizer`, `staff`. No default role or user was created.
Never use editable `user_metadata` for authorization. Refresh tokens after role
changes to receive updated claims.

Enabled November 5, 2026: Authentication > Auth Hooks > Customize Access Token (JWT) Claims,
Postgres schema `club_events_auth`, function `custom_access_token_hook`.
The function is SECURITY INVOKER, uses an empty search path, reads no tables,
and denies execution to public, anon and authenticated database roles.

Live SQL assertions passed for all three roles, unknown roles, spoofed user
metadata/top-level claims, and function privileges. Security advisors returned
no findings. No business records or users were created.

The saved Site URL is `http://localhost:5175/`, matching the client callback.
No wildcard redirects were added.

Still required: Google/Microsoft provider credentials,
administrator-assigned test roles, real PKCE login
and `/access` verification, and server-only PostgreSQL connection secrets.
Never place database passwords or service-role keys in the client or Git.
