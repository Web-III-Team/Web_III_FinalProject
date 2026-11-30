# Milestone 4 validation evidence

**Historical capture:** retained unchanged for its pinned source below. See the [November 30 source-pinned rerun](../milestone-4-peer-response/README.md) for the later 769-pass result; missing live-demo details are not filled by either automated run.

Source tree: `83792fd` on feature/milestone-4-security, captured after PR #85.
These are full stdout/stderr captures, with only workspace paths replaced by
`<workspace>` and terminal color escapes/trailing whitespace removed. They contain no live credentials.
Console timestamps are retained as emitted; the client-facing record date is
November 22, 2026 (America/Toronto). All commands exited successfully.

| Command | Complete output | Result |
|---|---|---|
| dotnet build ClubEvents.slnx --verbosity minimal | [Backend build](backend-build.txt) | 0 warnings, 0 errors |
| dotnet test ClubEvents.slnx --no-build --verbosity minimal | [Backend tests](backend-tests.txt) | 692 passed, 0 failed, 16 skipped, 15 suites |
| npm run build (src/ClubEvents.Client) | [Client build](client-build.txt) | Passed; existing bundle-size warning |
| npm test (src/ClubEvents.Client) | [Client tests](client-tests.txt) | 35 passed, 0 failed, 0 skipped (5 Node + 30 Vitest) |

No source change was needed for this rerun. The 16 skipped PostgreSQL checks are
historical Feedback 4, Clubs 6 and Events 6; they are not counted as passed.
The API journey tests use test issuer and storage doubles. No live authenticated
two-browser/Storage REST journey was run or implied by these logs. The user-directed
skip and real SQL provisioning checks are recorded in
[hosted verification](../../milestone-4-hosted-profile-verification.md).

[Signed-out browser screenshot](profile-signed-out.png) is smoke evidence only.
No teammate signoff is supplied by this automated evidence checkpoint.
