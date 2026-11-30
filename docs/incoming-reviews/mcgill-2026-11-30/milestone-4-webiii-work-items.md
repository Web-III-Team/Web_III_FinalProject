# Web-III-Team — finished Milestone 4 work-item drafts

Reviewed repository: https://github.com/Web-III-Team/Web_III_FinalProject
Revision: `feature/milestone-4-security` at `9750ecbd01b448759af78c6f7d2da6cce9653cbf`. Reviewing team: McGillPortal; reviewing member: Amarachukwu Kalu-Awa. Review date: 2026-11-29.

**Draffiled. Confirmed by the reviewer; second-teammate confirmation pending.** Do not assign an owning-team member. Owner team: search existing items first (public search found no match), append this evidence when matched, otherwise file a new item linked to Milestone 4 and assign your own owner. No patch is supplied.

## F1 — Add an image dimension cap and upload rate limit to Profile pictures

Severity: **P2**. Area: **profile picture**. Tracker link: PENDING.

### Description

Your threat model (T14) calls for host rate limits and image dimension and resource limits. The validator accepts any dimensions inside the 2 MB file cap (up to 65535 x 65535 for JPEG and 2^31-1 for PNG), and no rate limiting exists. A small file declaring huge dimensions is stored and later served to clients that decode it. Repeated uploads are not throttled.

### Evidence

- `src/Profile.Domain/Services/ProfileImageValidator.cs`, `ReadPng` and `ReadJpeg`: width and height are only checked for zero.
- `git grep -nE "RateLimit|AddRateLimiter" -- src` returns nothing; `git grep -nE "MaxWidth|MaxHeight|MaxPixels|MaxDimension" -- src tests docs` returns only client styling.
- `docs/threat-model.md`, row T14: backend request limits, dimensions and rate limiting "need audit".
- `tests/Profile.UnitTests/Domain/ProfileImageValidatorTests.cs` has no oversize-dimension case.

### Acceptance criteria

- [ ] An image within the byte and dimension limits is accepted.
- [ ] A PNG or JPEG of 2 MB or less whose width x height exceeds the documented cap returns the documented client error and leaves the saved profile unchanged.
- [ ] More than N picture uploads per user per minute return 429.
- [ ] Automated tests cover all three.

## F2 — Update the threat model to match the implemented Profile backend

Severity: **P2**. Area: **agent guidance** (documentation). Tracker link: PENDING.

### Description

`docs/threat-model.md` says the Profile backend is "planned at this branch baseline, not implemented or verified", and T03, T06, T07, T08 and T14 still read as pending, while Profile.Api and 114 Profile tests exist. A reader cannot tell what is verified.

### Evidence

- `docs/threat-model.md`, status paragraph (~L25-26) and rows T03-T14.
- `src/Profile.Api`; `tests/Profile.IntegrationTests/ProfileAuthTests.cs` (cross-user, expired, wrong issuer and audience cases).

### Acceptance criteria

- [ ] Each threat row links to its automated test or manual check and shows current status.
- [ ] The "not implemented" statement is removed or correctly scoped.

## F3 — Refresh Milestone 4 evidence for the reviewed commit

Severity: **P2** if evidence is graded, otherwise **P3**. Area: **tests**. Tracker link: PENDING.

### Description

`docs/evidence/milestone-4/README.md` is captured at `83792fd` and reports 692 backend tests. At `9750ecb` the run gives 769 passed and 16 skipped. The live two-browser journey is recorded as performed by a teammate without storage mode, revision or screenshots.

### Evidence

- The evidence README.
- `dotnet test ClubEvents.slnx --no-build` at `9750ecb`: `evidence/test-summary.json` and `evidence/webiii-test-output.txt` in the reviewing package.

### Acceptance criteria

- [ ] Evidence names the commit it was captured on and matches a fresh run.
- [ ] The live demo record includes storage mode, commit and screenshots.

## F4 — Add ownership and upload checks to the review and testing guidance

Severity: **P2**. Area: **agent guidance**. Tracker link: PENDING.

### Description

The code-review agent's authorization checklist and the testing agent and skill cover role-claim cases only (401, 403 wrong claim, 2xx). Nothing asks an agent to check object-level ownership (changing an id to reach another user's data), file-upload validation (type, size, dimensions, failure leaves data unchanged) or a wrong-audience token. Your Profile tests do have these cases, but the guidance would not catch a missing one in a later change.

### Evidence

- `.github/agents/code-review.agent.md`, "Authentication & Authorization": no ownership or upload item.
- `.github/agents/testing.agent.md` ~L38-42 and `.github/skills/testing.md` ~L18-21: no ownership or wrong-audience scenario.

### Acceptance criteria

- [ ] The review agent reports a missing cross-user test and a missing upload-failure test as a finding.
- [ ] The testing agent and skill list wrong-audience, cross-user read and replace, and rejected-upload-leaves-data-unchanged scenarios.
- [ ] Recommendation only; the reviewing team does not edit your agents.
