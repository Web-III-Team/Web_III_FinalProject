# Milestone 4 Part 2 — Peer Review Record

**Reviewing team:** Web-III-Team (JadenMayoff)  
**Reviewed repository:** https://github.com/MariyaBenlazrek/TheMissingPiece  
**Commit reviewed:** `5dadf8b359068b33a6c377084ea39163c54a6090` (tip of `master`, 2026-11-29)  
**Reviewer:** Jaden Mayoff  
**Review date:** 2026-11-29

---

## Summary

The Missing Piece is a six-service ASP.NET Core mystery-game platform. The team built a solid security baseline for Milestone 4: JWT bearer auth is consistent across all six APIs, ownership checks prevent IDOR on investigations and profiles, the profile picture implementation validates bytes not filenames, and the cross-device flow is properly data-level (each device signs in independently). The documentation and test coverage are thorough for most areas.

One **P1 confirmed finding** was filed: a shared service-to-service secret is committed in source control in two `appsettings.json` files. Everything else reviewed passed.

---

## Findings considered

### CONFIRMED — Filed as work item

#### F1 · Service-to-service shared secret committed in source control (P1 — Secrets)

**Observed:** `ProgressService` calls `GET /api/cases/{id}/solution` on `CaseService` to reveal the mystery answer to a player who has found all evidence. The two services authenticate this call using a shared `X-Service-Key` header. The secret value `missingpiece-dev-key` is committed in plain text in both services' `appsettings.json` files:

- `src/ProgressService.Api/appsettings.json`, line 12: `"Key": "missingpiece-dev-key"`  
- `src/CaseService.Api/appsettings.json`, line 9: `"Services": { "Key": "missingpiece-dev-key", ... }`  
- `tests/Platform.IntegrationTests/PlatformFixture.cs`, lines 27 and 54: same value used in platform tests

The threat model states: *"No secrets in the repo — verified by git log --all -S 'SigningKey' (empty)."* The service key was not included in that grep, so the check passed while the secret remained.

**Impact:** Anyone with read access to the repository can retrieve the case solution for any mystery without being authenticated or owning an investigation. The endpoint is `[AllowAnonymous]` and only checks this header value.

**Evidence:**
- `src/CaseService.Api/Controllers/CasesController.cs`, `Solution` action — `AllowAnonymous`, validates `X-Service-Key` against `Config["Services:Key"]`
- `src/ProgressService.Api/Services/ProgressSources.cs`, `TrySolutionAsync` — sends `X-Service-Key` from `config["Services:Key"]`
- `src/CaseService.Api/appsettings.json` — `"Key": "missingpiece-dev-key"` committed
- `src/ProgressService.Api/appsettings.json` — same value committed

**Work item filed:** https://github.com/MariyaBenlazrek/TheMissingPiece/issues/44

---

### REJECTED — Not filed

#### C1 · `RequireSignedTokens` and `RequireExpirationTime` not explicitly set

The JWT bearer setup does not explicitly set `TokenValidationParameters.RequireSignedTokens = true` or `RequireExpirationTime = true`. **Rejected:** these both default to `true` in Microsoft's JWT handler. Not setting them is not a defect. The auth tests confirm that unsigned and expired tokens are rejected.

#### C2 · `IncludeErrorDetails` not set to `false`

Not set explicitly. **Rejected:** `IncludeErrorDetails` defaults to `false` in non-Development environments in ASP.NET Core. The team's test results confirm 401 responses do not expose internal detail.

#### C3 · `RequireHttpsMetadata` disabled in Development

All six services set `if (builder.Environment.IsDevelopment()) o.RequireHttpsMetadata = false`. **Rejected:** This is the standard development pattern. The mitigation is correct — the flag is only relaxed in Development, and production uses HTTPS with Keycloak at `https://localhost:8443`.

#### C4 · `EvidenceService` has no dedicated `AuthTests.cs` file

`EvidenceService.IntegrationTests` does not have a file named `AuthTests.cs`. **Rejected:** the auth cases (missing token → 401, expired → 401, wrong issuer → 401, wrong audience → 401, wrong signing key → 401) are present in `EvidenceApiTests.cs` lines 188–216. Coverage exists, just not in a dedicated file.

#### C5 · `InvestigationService` has no dedicated `AuthTests.cs` file

Same situation. **Rejected:** the token validation cases (expired, wrong issuer, wrong audience, wrong key) are in `InvestigationsApiTests.cs` lines 65–68 as `TheoryData<string>`. Coverage exists.

#### C6 · `Services:Key` JSON placement under `Services` section looks like a formatting mistake

In `ProgressService.Api/appsettings.json` the `Key` field is nested inside the `Services` object alongside `Investigation`, `Case`, etc. This is intentional — `config["Services:Key"]` reads it correctly. **Not a finding** (this is part of F1 above, not a separate structural defect).

#### C7 · Profile picture stored on local filesystem, not object storage

The `FileProfilePictureStore` stores images in a local directory. **Rejected:** the team explicitly accepts this as a residual risk and documents the migration path (`IProfilePictureStore` interface, environment variable `ProfilePictures:Path`). A framework/storage choice difference is not a finding per the assignment rules.

#### C8 · Image check is structural, not a full decode

**Rejected:** explicitly accepted and documented as a residual risk in the threat model. The `nosniff` header mitigates the client-side impact.

---

## Layering

Reviewed all six `*.Domain.csproj` files — none reference `EntityFramework`, `AspNetCore`, or `Extensions.*`. Domain projects are clean. Controllers delegate to application services; no business logic found in controllers.

## Secrets and configuration

- `.env` and `.env.local` are gitignored ✓  
- No JWT signing keys in source ✓  
- Keycloak admin password comes from gitignored `.env`, realm file uses a placeholder ✓  
- Client uses only PKCE + authorization code, no client secret ✓  
- **Exception: `missingpiece-dev-key` committed (see F1 above)**

## Authentication

All six APIs configure `AddJwtBearer` consistently: authority from config, audience from config, `MapInboundClaims = false`, `ClockSkew = TimeSpan.Zero`. Auth tests covering missing/expired/wrong-issuer/wrong-audience/wrong-key tokens exist for all six services. Revocation gate (`jti` check against Identity) is wired in all six services. ✓

## Authorization

IDOR protection confirmed:
- Investigations: `GetAsync` calls `GetOwnedAsync(userId, id)` which filters by `UserId` ✓
- Profile picture: `PUT /api/users/me/picture` has no `{userId}` route parameter — owner comes from token `sub` ✓
- Cross-user read test `Another_user_cannot_read_a_picture_by_changing_the_id_but_admin_can` confirms 403 ✓

## Profile picture

Format detection from bytes (PNG signature / JPEG SOI), 2 MB cap, structure validation, atomic write (temp file → move), consistent failure (profile unchanged on bad upload), `Cache-Control: private, no-store`, no key/URL/token in response. Cross-device journey tested end-to-end. All requirements met. ✓

## Tests

| Service | Auth tests (missing/expired/wrong-issuer/audience/key) | IDOR / ownership | Contract |
|---|---|---|---|
| Identity | ✓ `AuthTests.cs` | ✓ cross-user picture tests | ✓ `ProfilePictureContractTests` |
| Case | ✓ `AuthTests.cs` | n/a (shared content) | ✓ `RevocationClientContractTests` |
| Investigation | ✓ in `InvestigationsApiTests.cs` | ✓ `Get_ReturnsNotFoundForAnotherUsersInvestigation` | ✓ `EvidenceClientContractTests` |
| Evidence | ✓ in `EvidenceApiTests.cs` | n/a (shared content) | — |
| Interview | ✓ `AuthTests.cs` | n/a | — |
| Progress | ✓ `AuthTests.cs` | n/a | — |
| Platform | — | — | ✓ `PlayerJourneyTests` (E2E) |

---

## Inbound finding — their review of our repository

The peer team reviewed our `feature/milestone-4-security` branch and filed one finding against our Profile service:

**Title:** Reject profile-picture uploads whose dimensions exceed a documented limit  
**Severity:** P2 — Profile picture  
**Work item:** https://github.com/Web-III-Team/Web_III_FinalProject/issues/97 (assigned to DylanMassouras)

`ProfileImageValidator` reads width and height from the PNG/JPEG header but only rejects zero dimensions. Files under 2 MB with arbitrarily large declared dimensions are accepted and stored. The finding is valid — our threat model does not document a dimension limit and no max-dimension rule exists in `ProfileImageRules`.

---

## Skill / agent update

**Reviewed our own process against this finding.**

F1 (committed service key) exposed a gap in our review checklist: we grep for JWT signing keys and Supabase service-role keys but not for custom shared secrets used in service-to-service calls. The threat model check the other team ran missed `Services:Key` because the grep pattern targeted `SigningKey` specifically.

**Update made:** Added a check to our review process (see skill update on this branch) — when reviewing secrets, also search for custom header-based service-to-service keys and confirm they are not committed in any `appsettings*.json` or similar config file checked into source control.

No agent guidance update was needed for our own project — we do not use a shared service key pattern. The update is a review procedure addition only.

---

## Who confirmed findings

Jaden Mayoff reviewed the code and confirmed F1 by tracing `Config["Services:Key"]` in `CasesController.cs` to the committed value in `appsettings.json` and verifying the endpoint is `[AllowAnonymous]`.
