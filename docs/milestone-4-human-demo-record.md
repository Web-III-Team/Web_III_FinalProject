# Two-browser demonstration — human test record

Reported November 22, 2026 (America/Toronto). Tester/reporting owner: Dylan Massouras.
Work item #36; manual demonstration task #58.

Dylan reported: “ive tested the two browser demo record it as not skipped”.
Asked whether independent same-account sign-ins, picture upload/replacement,
cross-user denial, and isolated sign-out passed, Dylan replied: “all”.

## Reported results

| Manual behavior | Human-reported result |
|---|---|
| Independently sign into the same account in two browsers | Passed |
| Upload on the first browser; picture visible in the second | Passed |
| Replace the picture; second browser sees the replacement | Passed |
| Another user cannot read or replace the first user's picture | Passed |
| Sign out the first browser; second browser continues working | Passed |

**Current status: manual behavior testing completed and reported passed by Dylan;
not skipped.** This supersedes the earlier user-directed deferral. The earlier
agent readiness inspection remains a historical observation, not the current
human test status. This record reports the human's results rather than an agent
rerun or independently observed browser session.

## Evidence boundaries

The reply did not identify persistent versus in-memory mode; “all” answers the
behavior checklist but does not select between those alternative storage modes.
Browser/device names, exact tested commit, individual execution timestamps, raw
HTTP responses/byte hashes/updatedAt comparisons, and screenshots were not supplied.
No API/database TLS, backend-restart persistence or privileged-key configuration
result is inferred. Existing signed-out UI screenshot is separate smoke evidence,
not a photograph of this human-run demonstration.

Task #58's execution is no longer skipped; its requested screenshot artifacts
still need attaching. Keep remaining evidence/review requirements visible without
claiming an independent teammate approval or repeating passwords/tokens in reports.
The test date itself was not specified; November 22 is the reporting date.

## Historical automated evidence at the attestation checkpoint

At this original checkpoint, captured results were 692 backend passed, 0 failed, 16 PostgreSQL checks
skipped; 35 client passed, 0 failed/skipped; backend build 0 warnings/errors. No
application source changed and tests were not rerun for this attestation update.
The 16 database skips are unrelated to this manual-status correction and remain
skipped. See [full logs](evidence/milestone-4/README.md).

## November 30 evidence clarification

Incoming peer review flagged missing exact tested revision, storage mode and screenshots. Those fields remain unknown; do not reconstruct them from later setup instructions or from automated tests. The original human-reported behavior remains passed, not skipped. [Fresh automated evidence](evidence/milestone-4-peer-response/README.md) independently records 769 passed, 0 failed and 16 skipped against runtime source 9750ecb; it does not retrospectively verify this live session. Related #58/#99 remain the evidence follow-up references.
