# McGill — finished Milestone 4 work-item drafts

Reviewed repository: https://dev.azure.com/WebProg3Project/McGillPortal/_git/McGillPortal_Project  
Revision: main at `8e1649a4d21795f3473fe97d766ee898f6334e46`. Reviewing team: Web-III-Team; reviewing member: Dylan. Review date: 2026-11-30.

**Confirmed drafts, not filed. Dylan confirmed all four findings on 2026-11-30. Authenticated duplicate search remains blocked (HTTP 401).** Do not assign an owning-team member. Owner team: search existing items first, append this evidence when matched, otherwise file a new item linked to Milestone 4 and assign your own owner. No patch is supplied.

## F1 — Reject deletion of another member's public event

Severity: **P1**. Area: **authorization**. Human confirmer/date: Dylan, 2026-11-30 (explicit chat confirmation). Tracker link: PENDING.

### Description

A signed-in caller with events.write can delete a public event belonging to another member. A write-scoped token without member_id can also delete it. Public visibility is used as mutation permission, allowing loss of another user's event.

### Evidence

- McGillPortal.Data/Repositories/EventRepository.cs, DeleteAsync, lines 44-54: lookup accepts IsPublic OR creator equality.
- McGillPortal_ProjWeb3/Controllers/EventsController.cs, Delete, lines 54-59: requires events.write but passes null when member identity is missing.
- Independent existing-test-host probes with real signed test JWTs: staff owner POST 201; different student DELETE 204; owner read-back 404. Missing-member token DELETE of a second public event also 204.
- tests/McGillPortal.IntegrationTests/EventPostEndpointTests.cs covers other-member private deletion, but not the equivalent public deletion. Raw evidence: docs/evidence/milestone-4-part-2/mcgill-authorization-probes.txt in the reviewing repository.

### Acceptance criteria

- [ ] Authorized owner can delete their own event.
- [ ] Another member with valid write scope cannot delete a public or private event; documented denial status is returned.
- [ ] Missing member identity cannot delete an event.
- [ ] Re-reading after each rejected attempt shows the same event/data.
- [ ] Automated HTTP tests cover all cases using different identities and public/private state.
- [ ] Recommend their review agent explicitly distinguishes read visibility from mutation ownership.

## F2 — Reject nonstaff promotion of private events to public

Severity: **P1**. Area: **authorization**. Human confirmer/date: Dylan, 2026-11-30 (explicit chat confirmation). Tracker link: PENDING.

### Description

Public event creation is staff-only, but a student can create a private event and update IsPublic to true. This bypasses the public-event publishing restriction and makes the event visible to other readers.

### Evidence

- McGillPortal_ProjWeb3/Controllers/EventsController.cs, Create lines 37-38 rejects nonstaff public POST; Update lines 44-51 has no equivalent check.
- McGillPortal.Data/Repositories/EventRepository.cs, UpdateAsync line 37 persists incoming IsPublic for the owner.
- Signed student probe: direct public POST 403, private POST 201, same event public PUT 200, unrelated staff GET sees IsPublic=true.
- EventPostEndpointTests.EventCreate_PrivateAllowedForEveryone_PublicRequiresStaff tests POST but not the visibility transition. Raw probe output is linked in F1.

### Acceptance criteria

- [ ] Nonstaff private-to-public update returns the documented denial and preserves old visibility and fields.
- [ ] Nonstaff private event edits remain supported.
- [ ] An authorized staff owner can set public visibility.
- [ ] Changing another owner's event remains denied.
- [ ] Automated tests exercise role, ownership and old/new visibility, then re-read unchanged state after rejection.
- [ ] Recommend their review agent covers authorization of state-changing transitions as well as initial creation.

## F3 — Restore contract test compilation after removing caller-supplied author

Severity: **P1**. Area: **tests**. Human confirmer/date: Dylan, 2026-11-30 (explicit chat confirmation). Tracker link: PENDING.

### Description

The integration branch cannot complete a solution build or test run because a contract test still initializes a removed request property. The contract and cross-device test assembly is not executed, so the historical all-green evidence does not establish this revision's contract behavior.

### Evidence

- tests/McGillPortal.ContractTests/EventPostContractTests.cs, PostLifecycle_TypeAudienceAndAttachmentRoundTrip, line 46: initializes Author on PostRequest.
- McGillPortal.Client/Models/ApiModels.cs, PostRequest, line 251 onward: property absent; author is derived from the signed-in member elsewhere.
- dotnet build McGillPortal_ProjWeb3.slnx --no-incremental --no-restore => CS0117: PostRequest does not contain a definition for Author; 0 warnings, 1 error.
- dotnet test McGillPortal_ProjWeb3.slnx --no-restore => overall exit 1; 1,408 tests in other projects pass, contract project does not compile.

### Acceptance criteria

- [ ] Contract fixture matches the current caller-identity contract without reintroducing a caller-controlled author field.
- [ ] Clean solution build succeeds.
- [ ] Full solution test run executes the contract and cross-device suite; report passed/failed/skipped separately.
- [ ] Test retains an assertion that returned author comes from authenticated member identity.
- [ ] Update milestone evidence with actual integration SHA and fresh results.

## F4 — Correct the current integration branch startup guide

Severity: **P2**. Area: **agent guidance** (startup documentation). Human confirmer/date: Dylan, 2026-11-30 (explicit chat confirmation). Tracker link: PENDING.

### Description

A new reviewer following SETUP.md encounters a nonexistent frontend target and conflicting configuration/Compose instructions. Local-Setup.md also instructs switching to an earlier milestone branch, which would change the revision under review. These are executable guidance defects, not naming preferences.

### Evidence

- Docs/SETUP.md lines 16-17 references McGillPortal.Web and its launch profile; that project/path is absent. Attempting dotnet run --project McGillPortal.Web --launch-profile McGillPortal.Web returns "The provided file path does not exist".
- SETUP.md lines 29-31 and 66 document ApiBaseUrl; McGillPortal.Client/Program.cs uses McGillPortalApi:BaseUrl.
- SETUP.md line 40 invokes root docker compose, but only keycloak/docker-compose.yml is tracked; the advertised all-container stack is absent.
- Docs/Local-Setup.md lines 39-40 instructs switching WilliamDF_Milestone3, not the reviewed integration revision.
- Docker is unavailable on the review machine; this is recorded separately and is not the reason these paths/settings are wrong.

### Acceptance criteria

- [ ] One authoritative guide runs the current integration revision without switching to historical branches.
- [ ] Commands reference existing API and McGillPortal.Client projects, launch profiles and actual ports.
- [ ] Configuration keys match runtime code; secret values are provisioned outside source.
- [ ] Explain which services Compose actually starts and list remaining local prerequisites accurately.
- [ ] A reviewer can follow the instructions without editing project files; record a fresh startup verification.
