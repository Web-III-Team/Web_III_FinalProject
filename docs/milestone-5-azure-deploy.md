# M5-04 Azure hosting checkpoint

Owner: Dylan. Intended teammate reviewer: Jaden. Started December 5, updated December 6, 2026. This runbook preserves chronological results: the final section records a successful Standard Azure deployment with linked real evidence. Runtime database access and signed-in journeys remain unverified; the milestone is not complete.

## Selected destination and current access

Dylan asked to check for an existing team choice and choose if none existed. No Milestone 5 destination was found. Defaults are `rg-webiii-m5` and `canadacentral`, overrideable with AppHost parameters `azure-resource-group` and `azure-location`. Azure CLI 2.94.0 was installed portably in the task tools folder; Dylan completed device sign-in to **Azure for Students / John Abbott College**. No subscription identifier or credentials belong in this document.

The existing resource groups were unrelated; no existing Container Apps deployment or PostgreSQL server was found. Provider registration was requested for Microsoft.App, Microsoft.ContainerRegistry, Microsoft.OperationalInsights and Microsoft.ManagedIdentity. Provider registration alone creates no running application. Docker and WSL are unavailable on this machine; installing/enabling a Linux container engine may require Windows setup and restart. The connected Supabase project `Web3Proj` was confirmed active; this does not provide its database password or server storage key.

## Deployment model

- Seven .NET API containers and the existing React frontend share an Azure Container Apps environment and registry.
- **Public HTTPS:** client, Registration, Attendance and Profile. **Internal:** Clubs, Events, Venues and Feedback. Do not expose internal APIs to satisfy public health tests.
- Inter-service dependencies use HTTPS with the generated environment FQDNs, including `.internal` names. Production does not accept the Development-only `https+http` exception.
- API ingress forbids insecure access. Port 8080 has `/alive` and `/health` probes with the localhost Host header permitted by host filtering. Probes check host health; database readiness remains a separate check.
- Profile stays at one replica because its upload limiter is per instance. Restarting still resets the in-memory rate window; distributed enforcement remains future work.
- Each API receives only its own external database connection parameter. This checkpoint does not provision cloud databases or apply hosted schemas automatically. Local bootstrap remains local-only.
- The frontend is built with npm and served by an unprivileged Node container, not the Vite development/preview server. `/runtime-config.js` exposes exactly six public identity/API settings, never the service-role key or database connections. Runtime settings are authoritative. Production never falls back to localhost.

## Configure privately

From the repository root, use PowerShell 7 for deployment tools. The private configuration helper also supports Windows PowerShell 5.1:

```powershell
dotnet tool restore
pwsh -NoProfile -File scripts/configure-azure-secrets.ps1
pwsh -NoProfile -File scripts/configure-azure-secrets.ps1 -CheckOnly
```

The configuration helper prompts with hidden input, validates HTTPS settings and requires `SSL Mode=VerifyFull` on all seven connection strings, and writes via stdin to AppHost user-secrets outside source control. Check-only reports **setting names**, never values. This validates configuration syntax, not a TLS handshake. Do not paste credentials into chat or commit a filled JSON file.

To configure only the private Profile storage key while database setup is unfinished:

```powershell
pwsh -NoProfile -File scripts/configure-azure-secrets.ps1 -StorageKeyOnly
pwsh -NoProfile -File scripts/configure-azure-secrets.ps1 -CheckOnly -StorageKeyOnly
```

Use the actual server-side storage key from the team's Supabase project settings. Input is hidden. A `storage-key-only` readiness result covers that key alone; run the ordinary full check before deployment. Never substitute a publishable browser key or send the private key in chat.

The current Profile storage adapter sends the key as both `apikey` and a Bearer token. Use the existing legacy `service_role` JWT from **Settings → API Keys → View legacy API keys** for this adapter. Migration to modern secret keys requires an adapter change before legacy-key retirement; a modern `sb_secret_` value is not a JWT substitute. Keep either type server-side only.

Required public parameters: `auth-authority`, `auth-audience`, `supabase-url`, `supabase-publishable-key`, `oauth-client-id`, `client-origin`. Required private parameter: `supabase-service-role-key`, supplied only to Profile. Use the team's actual provider configuration and private `profile-pictures` bucket; verify the bucket name against Profile settings before provisioning.

| AppHost secret setting | Owning API setting |
|---|---|
| `ConnectionStrings:clubs-connection` | `ConnectionStrings:ClubsDb` |
| `ConnectionStrings:events-connection` | `ConnectionStrings:EventsDb` |
| `ConnectionStrings:registration-connection` | `ConnectionStrings:Registration` |
| `ConnectionStrings:attendance-connection` | `ConnectionStrings:Attendance` |
| `ConnectionStrings:venues-connection` | `ConnectionStrings:VenuesDb` |
| `ConnectionStrings:feedback-connection` | `ConnectionStrings:FeedbackDb` |
| `ConnectionStrings:profile-connection` | `ConnectionStrings:ProfileDb` |

Use durable, service-owned databases and restricted runtime roles. Apply each service's EF migrations or reviewed hosted schema with a separate provisioning identity. The local `AppHost.DatabaseSetup` tool deliberately refuses cloud destinations; do not bypass its check or reuse its development SQL as a production permissions setup. Hosted schema/policy checks, actual TLS, and connectivity from Container Apps must be verified before claiming persistence.

`client-origin` is independent of frontend resource references to avoid a deployment dependency cycle. If the final client URL is not known on the first deployment, use a known team-controlled HTTPS origin, then replace it with the exact deployed client origin and deploy again before any browser test. Do not use `*`, accept arbitrary origins, or report that first deployment as demo-ready. Register the exact `/oauth/callback` redirect and `/oauth/consent` page with the actual identity provider. API URLs are generated automatically at runtime; they are not image build arguments.

## Validate and deploy

```powershell
dotnet build ClubEvents.slnx
dotnet test ClubEvents.slnx --no-build
pwsh -NoProfile -File scripts/test-azure-publish.ps1
pwsh -NoProfile -File scripts/test-azure-secrets.ps1
pwsh -NoProfile -File scripts/test-azure-health-verifier.ps1
```

Run `npm ci`, `npm test` and `npm run build` in `src/ClubEvents.Client`. Artifact generation requires no cloud credentials or Docker; it is not an image build or deployment. The publish check regenerates Bicep/Dockerfile under ignored `.artifacts/` and checks ingress, secret references, discovery, probes, frontend URLs and entrypoint.

Once a Linux container engine is available, database/schema/storage setup is ready, and the reviewed code is merged, put Azure CLI on the current terminal's PATH and deploy from the repository root:

```powershell
az account show --query name -o tsv
dotnet aspire deploy --apphost src/AppHost/AppHost.csproj --list-steps
dotnet aspire deploy --apphost src/AppHost/AppHost.csproj
```

Confirm the selected group/region at the prompt. Capture sanitized deployment output, real image inventory, resource screenshots and URLs only after a real deployment. Keep subscription IDs, tokens and connection strings out of evidence. Use the example deployment manifest as a starting point, keep the four internal APIs internal, and run [the HTTPS verifier](milestone-5-deployment-verification.md#operator-instructions) against actual URLs. Verify internal health separately in Azure.

Execute [Dylan's signed-in demo](milestone-5-dylan-demo-script.md), including cross-service registration/attendance, private Profile upload/read across sessions, unchanged-picture rejection, ownership denial and upload rate limiting. Record the deployed commit, actual results and limitations. The team already has its presentation per Dylan; add actual deployment results to it after verification, then rehearse and record the fallback.

## Teardown

After grading, inspect `rg-webiii-m5` and verify it contains only this milestone's resources. Delete that exact resource group through Azure Portal, or use `az group delete --name rg-webiii-m5` and review the CLI confirmation. Deletion is irreversible: preserve required evidence first. Check for charges/resources left outside the group, and separately review any external PostgreSQL/storage resources. No teardown has been executed by this checkpoint.

## Validation record

- Backend: build **0 warnings/errors**, **848 passed / 0 failed / 16 PostgreSQL skipped**.
- Frontend: **40 passed / 0 failed / 0 skipped** (7 Node + 33 Vitest); production build passed with existing bundle-size warning, including final confirmation after the OAuth consent route update. npm audit: zero reported vulnerabilities.
- Generated Azure artifacts: **47 checks passed**, **0 failed**, **0 live Azure checks**. Initial production resource-name collision was found by publish validation and fixed using distinct `*-connection` names. Probe API compile errors and nullable warning were corrected before final validation.
- Secure setup validation: **9 isolated fictional-setting cases passed**, including missing configuration, malformed database connection, insufficient TLS, certificate bypass, insecure origin and output redaction; no live database checks. A PowerShell dictionary-adapter error was caught by the valid-input case and fixed before final validation. Existing HTTPS verifier: **24 offline cases passed**.
- Built frontend smoke test: **5 HTTP checks passed** for the built entry, bundled JavaScript, callback, consent and public runtime config, using fictional settings with no provider calls. The initial restricted loopback invocation was denied by the environment; the permitted rerun passed.
- Azure CLI recheck: all four requested providers are **Registered**. No resource group or billable deployment resource was created.
- Configuration readiness: **not ready**. Five public sign-in settings were securely reused from the existing ignored client configuration. The storage service-role key, final client origin and seven database connections remain unconfigured. Database TLS, private storage, image builds, actual deployment, live HTTPS and browser journeys remain **unexecuted**. No `deployment-output.txt`, live `public-urls.md` or Azure screenshot is fabricated.

Official references checked: [Aspire Container Apps](https://aspire.dev/deployment/azure/container-apps/), [JavaScript production hosting](https://aspire.dev/deployment/javascript-apps/), [SPA runtime configuration](https://aspire.dev/integrations/frameworks/javascript/#pass-runtime-configuration-to-spa-frontends), [portable Azure CLI](https://learn.microsoft.com/en-us/cli/azure/install-azure-cli-windows?pivots=zip).

## Diff review disposition

Fixed: production connection-resource name collisions; frontend runtime configuration and missing production server; production callback/consent routing; host-compatible explicit probes; development secret files excluded from the frontend image build context. No authentication bypass or sample-data fallback was added. Existing standalone development settings still work.

Deferred: image build and real deployment (Linux engine missing); managed database provisioning/permissions/migrations and TLS handshakes; private storage key/bucket verification; exact deployed origin and provider redirect setup; signed-in browser journey; actual cloud screenshots/URLs and teardown confirmation. Teammate review of this implementation is pending. None of these deferrals is recorded as a passing check or a completed milestone.

## Prerequisite continuation — December 5

- Docker Desktop **4.101.0** installed successfully from the verified official WinGet package; Docker client **29.10.1** responds. Docker's Linux engine cannot start yet because WSL is missing. Initial Microsoft WSL **3.0.5** installation failed with `0x80073d28` (administrator privileges required); an elevated installer was then requested. Installation/startup/restart completion must be checked before describing the engine as available.
- Supabase read-only check confirmed `profile-pictures` has `public=false`. No file upload/download, provider sign-in or storage-key verification was performed.
- Storage-key-only setup was added and validated: **11 isolated configuration tests passed, 0 failed** (the previous 9 plus missing/present scoped storage checks). No live database test was executed. Application code did not change in this continuation; earlier backend/frontend totals above were not rerun or increased.
- PR #118 and documentation PR #117 were still open, and #118 had no submitted teammate review when checked. No approval or merge is invented.

### Concrete database provisioning proposal — approval required

Create `rg-webiii-m5` in `canadacentral` and one PostgreSQL 17 Flexible Server named `pg-webiii-m5-dylan`, using **Burstable Standard_B1ms, 32 GiB storage, 7-day backup retention**. Initialize seven service-owned databases and separate restricted runtime roles. Generate strong provisioning/runtime passwords locally, save them only in user-secrets, and require `SSL Mode=VerifyFull`. Restrict initial firewall access to this workstation's public IPv4 address, obtained from `https://api.ipify.org?format=json`; do not allow all Internet addresses. Container Apps egress access needs its own exact firewall rules after environment provisioning. Runtime roles must not receive the deployment administrator connection.

Automatic approval review rejected the attempted provisioning command because the broad deployment request did not clearly authorize the exact billable-resource and external-IP-lookup side effects. **The command was not executed:** no resource group/server was created, no admin password was generated by that command, and no IP lookup was performed. Explicit user approval is required before retrying that action; do not bypass the rejection with another provisioning route. The approved hosted-application model additionally creates a registry, Container Apps environment, supporting identity/logging resources and eight app containers; these also incur Azure charges while provisioned/used. Pricing and available credit must be checked in the actual subscription before deploying. No cost estimate, successful deployment or free-tier guarantee is claimed here.

## Runtime prerequisite result — supersedes missing-engine status above

The elevated WSL installation completed with exit code 0. Verified **WSL 3.0.5** and its Linux kernel, restarted Docker Desktop, and `docker info` now reports **linux**. No Windows restart was performed. The first client build lacked Docker's newly installed credential helper on the terminal PATH; retrying with the official Docker bin directory on PATH succeeded.

All **eight local Linux container images built successfully**: seven APIs via the .NET container publisher and the frontend via the generated production Dockerfile. The frontend container passed **five HTTP smoke checks**, including the actual built bundle and OAuth routes, with fictional public configuration; its non-root `node` user was verified. It made no identity/storage provider calls and the test container was removed.

The previously skipped database tests were then run against a fresh disposable PostgreSQL 17 container with a short-lived test CA, a server certificate for localhost/loopback, `SSL Mode=VerifyFull`, separate test databases and a restricted Feedback reader. **Full backend result: 864 passed, 0 failed, 0 skipped.** The test container, test credentials and certificate files were removed afterward. This verifies local database behavior and local test TLS, not Azure networking, Azure TLS or Supabase persistence. Earlier 848/16 results are historical and remain accurate for their earlier runs.

Reproduce this local check after building the solution and starting Docker:

```powershell
pwsh -NoProfile -File scripts/test-postgres-isolated.ps1
```

The script creates only its own labeled local test container; it never uses hosted credentials or cloud resources. Its temporary files/logs remain under ignored `.artifacts/`, and its container cleanup checks the task label and exact container ID. [Concise local evidence](evidence/milestone-5/local-containers/README.md) records image IDs and results without raw credentials or large test logs.

**Still required:** explicit approval for the billable provisioning/IP lookup above, the private storage key, database provisioning and permissions, teammate review, actual Azure deployment and its protected browser/HTTPS evidence. Read-only Azure checks confirmed `rg-webiii-m5` does not exist and no PostgreSQL server was created. The working Linux engine does not complete those remaining tasks.

## Student-protected provisioning continuation — December 5

This section supersedes the earlier statements that no resource group/server exists. Dylan subsequently approved proceeding using student benefits/credit, with no pay-as-you-go upgrade or spending-limit removal. The authoritative Azure subscription API confirmed the student offer and `spendingLimit=On`; available credit was verified privately in Azure Education. Financial balances, expiry details and account identifiers are deliberately omitted from the repository. The older Sponsorships page did not show an active sponsorship; Education showed the current credit. The generic free-services page alone does not establish first-year eligibility for this account, so no zero-usage-charge guarantee is made.

Created `rg-webiii-m5` and PostgreSQL Flexible Server `pg-webiii-m5-dylan` in Canada Central: PostgreSQL 17 (reported minor 17.12), Burstable B1ms, 32 GiB, 7-day backup retention. Azure reports **Ready**. The administrator password was generated locally and saved only to AppHost user-secrets as `ConnectionStrings:Milestone5Admin`; the server name is `Deployment:PostgresServerName`. This administrator connection is never wired into an API or frontend. No external IP-lookup service was used, and no subscription upgrade/protection change occurred. Resource usage can consume student credit; this is not a claim that every meter is free.

The server was created with public networking disabled. Its public endpoint was subsequently enabled with **zero firewall allow rules** in preparation for exact-source rules; this still blocks all clients. An early firewall-list CLI argument was corrected from `--name` to `--server-name`, and an independent successful query confirmed zero rules. A VerifyFull connection attempt while blocked timed out; it is **not** a successful cloud TLS or database test.

Azure Portal reported the workstation address through its own current-client-IP control, without an external lookup. A command to add one exact-address provisioning rule was then rejected by automatic approval review because specific authorization for persistent network access was missing. **That command did not run and no allow rule was created.** Explicit approval is now required for a temporary workstation-only rule on port 5432, removed after schema/permission verification. Do not use an allow-all Internet or allow-all Azure rule, or another route to bypass the rejection. Seven service databases, runtime roles and schemas remain uninitialized, and the private storage key remains unconfigured.

The hosting model now bounds each API/frontend to **one replica**. Six idle APIs and the frontend can scale to zero; Profile retains one warm replica to avoid discarding its per-instance upload limit merely due to an ordinary idle period. Restarts can still reset that non-distributed limit. HTTP cold starts must be warmed/rehearsed before the demo. Registry defaults remain Basic; only choose a different tier after verifying its actual benefit eligibility. Teardown remains required after grading.

Validation for this configuration checkpoint: **63 generated deployment-artifact checks passed, 0 failed, 0 live Azure application checks**. These include replica caps, intended idle scaling and HTTPS ingress. The AppHost builds cleanly through that check. Previous local backend **864/0/0**, frontend **40/0/0**, and container smoke results are retained as prior verified runs; they were not rerun or relabelled as cloud checks. No application containers, registry or Container Apps environment have yet been deployed. PR #118 still needs teammate review.

## Verified database and private-storage checkpoint — December 5

This section supersedes the earlier uninitialized-database and missing-storage-key status while preserving the review history. Dylan explicitly approved temporary workstation-only database access. All seven service databases were initialized with separate restricted runtime roles; Clubs, Events, Registration and Attendance use their EF migrations, and Venues, Feedback and Profile use the table-only scripts in `database/azure`. No development seed was applied. Existing hosted Supabase schema/policy work is preserved.

The explicit operator command is `pwsh -NoProfile -File scripts/initialize-azure-databases.ps1 -Initialize`. It requires the approved exact-source firewall rule, Docker, built migration projects and private AppHost settings. It uses a local PostgreSQL client with trusted CA certificates, requires VerifyFull, saves generated runtime credentials outside source control, and refuses unrecognized existing credentials rather than rotating them. It does not create firewall rules or seed data automatically. Remove temporary operator access after use.

**Passed:** initial provisioning and a complete repeat run each verified all seven runtime connections with validated TLS, restricted role attributes, denial of CONNECT to the other six service databases, and the required permissions on owned business tables. Runtime roles have no schema/database CREATE permission. EF migration history is excluded from runtime DML grants. These are live Azure database connection/ACL checks, not end-to-end HTTP or CRUD workflow tests. The temporary workstation firewall rule was removed, and a separate successful query confirmed **zero firewall allow rules**. Container Apps runtime connectivity still requires narrowly scoped networking and verification.

**Passed:** the private configuration helper's 11 isolated cases under Windows PowerShell 5.1 and the same 11 under PowerShell 7, with zero failures in each run; solution build with zero warnings/errors. The CA bundle missing from the initial local SQL client and a leaked container certificate-path environment setting were corrected before the successful database runs; certificate validation was not disabled.

Dylan entered the legacy storage key using the hidden local prompt. A subsequent read-only authenticated Supabase request **passed**, confirming the `profile-pictures` bucket exists and remains private. No key value was logged or committed. Upload/download and signed-in persistence checks are **unexecuted** for this Azure checkpoint. The configuration readiness check now reports only `Parameters:client-origin` missing.

**Remaining:** PR #118 has no submitted teammate review at this check. Obtain the required different-member review and merge before deploying this implementation. The final frontend origin does not exist yet; obtain the actual Container Apps address, set the exact HTTPS origin, configure the provider callback/consent addresses and verify before accepting the browser demo. No fictional hostname, wildcard origin or localhost production fallback was configured. Application deployment, runtime database networking, live app HTTPS, signed-in journeys and final deployment evidence remain unexecuted. Earlier local test totals are retained as historical results and were not rerun for this configuration-only continuation.

## External review and fixes — December 6

Dylan reported that a teammate reviewed PR #118 but cannot currently access GitHub. The supplied screenshot records an AI-assisted review with **hold approval**, not an approval: (1) trailing-slash client origins could pass setup and break CORS; (2) a failed runtime-config script load could leave the object undefined and allow baked production settings. The screenshot does not establish reviewer identity, approval, or review of later commits. No formal GitHub approval or independent human signoff is fabricated.

Both findings were reproduced in the source and fixed: setup strips trailing slashes before saving client origins, including previously saved values, while read-only readiness rejects unnormalized stored origins. Production config returns empty settings when the runtime object is absent; build-time fallback is Development-only. Regression checks cover trailing-slash readiness and absent runtime configuration with stale baked settings.

Validation: configuration checks **12 passed / 0 failed** in each of Windows PowerShell 5.1 and PowerShell 7; frontend **41 passed / 0 failed / 0 skipped** (7 Node + 34 Vitest); production frontend build passed with the existing bundle-size warning. These checks do not exercise live Azure application endpoints. Dylan explicitly instructed proceeding with merging after the fixes; that operational authorization is recorded separately from the screenshot's withheld approval. Any merge without a recorded different-member approval remains a review-gate exception, not a retroactive pre-merge approval.

## Provisioning compatibility checkpoint — December 6

PR #118 merged as 82241e9 after Dylan's explicit instruction; the external review's withheld approval and review-gate exception remain documented above. The first real infrastructure run created the Basic registry and the Container Apps environment but failed on the optional managed Aspire dashboard: Azure returned ExpressEnvironmentResourceNotSupported for DotNetComponent. The environment itself reports Succeeded. Disabled the unsupported cloud dashboard using WithDashboard(false), preserving local Aspire and API health checks. Official reference: https://aspire.dev/deployment/azure/aca-deployment-aspire-cli/ . Generated deployment validation passed all 63 checks after the change; no cloud app check is claimed.

The environment now provides its real default domain. Set client-origin to the generated client hostname under that domain, without a trailing slash, using private AppHost configuration. Full configuration syntax readiness now passes with no missing settings. This is the environment-assigned intended client address; successful app creation, live HTTPS and provider redirect verification are still required.

Deployment requires Azure settings and parameters in the deploy process environment; AppHost user-secrets alone did not resolve them in the deployment pipeline. Use Azure__SubscriptionId/TenantId/ResourceGroup/Location with the existing signed-in student account and AzureCli credentials. Supply Parameters__ names with hyphens replaced by underscores, and private connection configuration through environment variables. Do not print values or put secrets in command arguments. Failed attempts and canceled prompts were not recorded as successful deployments.

## Standard consumption correction — December 6

The first full deployment pushed all eight images and created the frontend, but Azure rejected all seven API creations with ExpressDotnetRuntimeNotSupported. Inspection through the current API confirmed the environment was Express, despite the older generated template containing a consumption workload profile. Express also does not support the required internal service-discovery design. Disabling the dashboard alone was insufficient; this failed attempt is not a working deployment.

Added `infra/azure/standard-environment.bicep`, using the current 2026-07-01 API and explicit environmentMode WorkloadProfiles with only the Consumption profile. It reuses the existing milestone Log Analytics workspace, resource group and region. AppHost references that explicitly provisioned environment as an existing resource, retaining internal APIs, HTTPS, per-service secrets and probes. No premium profile, database recreation, public internal-API workaround, or broad database firewall rule was introduced. The old partial Express app/environment will require cleanup after replacement readiness; they contain no application records, and the PostgreSQL server is separate.

Generated deployment checks: **66 passed / 0 failed**, including the explicit Standard consumption mode, existing-environment reference and omitted dashboard. This supersedes the earlier 63-check total. The environment provisioning operation was still pending at this checkpoint; no replacement HTTP success is claimed. Reference: https://learn.microsoft.com/en-us/azure/container-apps/express-overview .

## Actual Standard deployment and verification — December 6

**Deployment succeeded** using `dotnet aspire deploy` from bb85eb1d0bae8500e8449e3d827d3dabdaff2050. Azure reports all seven APIs and the frontend Succeeded/Running in `acaenv-m5-standard`; the registry contains eight repositories. Public frontend: https://client.orangerock-10e38b5d.canadacentral.azurecontainerapps.io . Four internal APIs remain internal. The empty failed Express environment and its stateless frontend were removed only after verifying replacement readiness. Databases, restricted roles and stored pictures were preserved. No subscription upgrade or spending-limit removal was performed.

The first Standard deployment still had the old Express origin cached. A live browser connection check exposed this; a completed redeployment with exact .NET environment setting names and refreshed deployment cache corrected it. **For this C# AppHost preserve hyphens:** `Parameters:client-origin` maps to `Parameters__client-origin`, not `Parameters__client_origin`; the earlier generic underscore advice above did not configure the intended parameter. Pass `ConnectionStrings__<service>-connection` using the actual private values too. Read values in-process from local user-secrets, supply process environment variables without logging them, and clear them when finished. Never paste values into command arguments or commit a populated parameter file. Verify deployed origins against the final manifest rather than relying only on syntax checks.

The exact Azure OAuth callback was registered through the existing server-side admin SDK; all existing local callbacks were preserved. Supabase Site URL now points to the deployed frontend, and the OAuth Server page visibly confirmed `/oauth/consent` under that origin with dynamic app registration still disabled. The project-wide default consent UI now uses Azure; a local OAuth client's registered callback is preserved but its consent screen may be hosted on Azure. No sign-in credentials or provider secrets were committed.

**Passed live checks:** 7 public HTTPS/host-health checks; 4 internal `/health` checks from the deployed frontend container over HTTPS; 3 exact-origin CORS checks; 3 missing-token 401 checks; 3 untrusted-origin CORS denial checks. The deployed browser showed Registration **Connected**. The public verifier intentionally still labels four internal checks unexecuted in its own output; the separate internal-health evidence records their later successful execution. These host probes do not prove database readiness or authenticated business workflows.

**Still unexecuted:** runtime database access/CRUD, signed-in cross-service journey, private image upload/replacement/persistence on Azure, role/ownership/rate-limit browser scenarios, screenshots/rehearsal/fallback recording and final submission checks. Azure reports 161 possible shared outbound IPv4 addresses for these containers; no database rules were added. Dylan was asked whether to allow exactly those addresses for the demo (never allow-all Azure). The prior temporary workstation rule remains removed. TLS/roles verified during provisioning do not establish Container Apps connectivity while the firewall is closed. Approval for this broader runtime source set is pending; do not treat silence as approval.

[Sanitized real deployment evidence](evidence/milestone-5/azure/README.md) contains the manifest, resource/registry inventory and actual checks. #106 remains open until the required database-backed/signed-in evidence is complete. No later teammate approval is invented; the review-gate exception remains recorded above.

## Runtime firewall and SQL connectivity — December 6

After the 161 shared outbound-address scope was explained, Dylan asked to fix the documented blocker. Applied only the exact Azure-reported IPv4 addresses for the Standard deployment, using individual `m5-aca-*` PostgreSQL firewall rules with equal start/end addresses. No allow-all Azure/Internet rule, workstation rule, password rotation, new database privilege, TLS bypass or authentication exception was introduced. These are shared hosting addresses, not a private per-team network boundary. Retain restricted passwords/roles and VerifyFull; use private networking or controlled dedicated egress for stronger production isolation. Remove the demo rules/resources during teardown; if Azure's source set changes, review and verify the new set rather than widening ranges automatically.

**Passed:** seven deployed secret configurations match the saved per-service settings, owned database/login and VerifyFull mode, reported as booleans only. **Passed live runtime SQL checks: 3** — Registration, Attendance and Profile each connected from its own deployed API container using its own existing connection environment, verified current database/login and `pg_stat_ssl.ssl=true`. The temporary package-free operator probe performed read-only SQL, exposed no HTTP endpoint, exported no passwords, and was removed from each container afterward. The first probe needed the ASP.NET shared framework in its temporary runtime configuration; an oversized console command was rejected before execution. Corrected the operator probe and reran successfully; neither issue required application changes or weakened TLS. Optional GSSAPI-library diagnostics appeared before successful password/TLS connections and were not counted as failed SQL checks.

**Unexecuted in this continuation:** SQL handshakes inside Clubs/Events/Venues/Feedback; authenticated HTTP CRUD, signed-in cross-service journey, private picture upload/replacement/persistence and role/ownership/rate-limit browser scenarios. Previous host-health checks and the seven provisioning-time database checks remain separate historical results. No application source changed in this networking continuation; the application build/test suites were not rerun or relabeled as cloud checks. The temporary local operator probe built with zero warnings/errors. Sign-in navigation successfully reached the deployed email/password form; this is not a completed sign-in. User account entry is required next, with no password/token pasted into chat. Keep #106 open pending that evidence.

Final independent firewall verification: **161 expected / 161 present**, exact address sets match, **0 broad allow rules**, workstation rule absent. The Azure rollout completed; actual addresses remain only in ignored local operator files.

## Signed-in Profile and account role checkpoint — December 6

Dylan completed hosted OAuth sign-in personally. The deployed UI showed Signed in, and the authenticated Profile request returned no existing picture. Uploaded a newly generated fictional 64x64 PNG through the normal private Profile flow. The UI showed the saved image and successful update; after a full page reload and reopening Profile, the same image and update time remained visible. **Passed:** hosted sign-in, authenticated Profile access, real cloud picture upload/read, and persistence across a page reload. This does not establish second-browser persistence or a full service journey. The fictional test picture remains on the demo account; no existing picture was replaced. No private picture URL, account email/UUID, token or password is published.

Registration's permission check then denied access with HTTP authorization behavior (Profile remained usable). Read-only provider inspection found all three accounts lacked the trusted `app_metadata.user_role`; the documented access-token hook already existed and the dashboard showed ENABLED. Dylan identified his own project account privately and explicitly selected **staff** for the full team demo. Updated only that account through the admin SDK, preserving its other app metadata, and verified the saved staff role; no other account changed. This is an authorized demo-account role assignment, not an API policy bypass or a grant to all users. Account details remain outside public documentation.

Existing access tokens do not gain new claims from metadata changes. Signed out the old browser session and opened a fresh hosted sign-in form. **Pending human action:** Dylan must sign in again to obtain a role-bearing token before staff permissions and cross-service flows can be verified. Do not describe the old permission denial as a passed staff check. No auth hook was disabled, no user-editable metadata was trusted, and no application source/test suite changed in this operator/browser checkpoint.

[Browser evidence summary](evidence/milestone-5/azure/signed-in-profile-checks.json) records observed passes and unexecuted workflows. Picture replacement, second-browser persistence, ownership denial, rate limits and the event/registration/attendance journey remain unexecuted on Azure. #106 remains open until required evidence is complete.

## All-client redeployment preparation — December 6

Reviewed merged PR #125 at e39deef against the previously deployed bb85eb1. It adds production hosting/runtime configuration for Clubs & Events, Venues and Feedback clients, exact per-client origin parameters, Clubs/Events CORS and related tests/routes. The deployment model is now **four frontends and seven APIs**, and **all seven APIs have public HTTPS ingress** so their browser clients can call them. This intentionally supersedes the earlier four-internal-API model; JWT/role/ownership policies remain required. Three additional frontends use zero idle replicas and one maximum replica. Existing Standard consumption infrastructure, database ownership, TLS, role settings and private storage are preserved.

Predeployment validation: backend build **0 warnings/errors**; full backend suite with isolated local PostgreSQL/VerifyFull **886 passed / 0 failed / 0 skipped**; four frontend suites **98 passed / 0 failed / 0 skipped** (41 main, 43 Clubs & Events, 7 Venues, 7 Feedback); all four production builds passed (existing main bundle-size warning); generated Azure deployment **100 checks passed / 0 failed**; secure configuration **24 passed** in each of PowerShell 7 and 5.1. These are local checks, not proof of the pending cloud redeployment.

Dependency audit found an affected WebSocket dependency in Clubs & Events and React Router advisories in Venues/Feedback. Applied a compatible WebSocket lockfile patch and pinned react-router-dom 7.18.7 for the two affected clients: version 6 has no patch for the reported current advisory ranges. Their existing declarative routing APIs compile and their tests/builds pass after updating; signed-in route journeys remain teammate acceptance work. All four client audits now report zero vulnerabilities. Reference: https://github.com/advisories/GHSA-x8j4-g9rr-8j87 .

Student offer and spendingLimit=On were rechecked without publishing account/financial identifiers. The three new client origins were derived from the existing Standard environment's actual domain and saved privately. Full configuration syntax readiness passes. No auth rate-limit adjustment, new role grant, database seed/migration or firewall expansion was performed for this preparation. The previous signed-in Profile evidence remains historical; remaining teammate acceptance tests are not claimed complete.

## All-client redeployment result — December 6

Actual deployment from 44ecb0a completed with exit 0. Four frontends/seven public HTTPS APIs have ready revisions; eleven registry repositories. Final live smoke: **85 passed, 0 failed, 0 skipped**; separate overlapping public health: **15 passed, 0 failed, 0 skipped, 0 unexecuted**. Initial smoke had one incorrect authentication expectation for the intentionally public Feedback summary; preserved that result and corrected the target to protected records before the successful rerun. The public empty-summary/invalid-ID checks also passed against real PostgreSQL. Existing 161 exact database source rules still match; no network expansion or data migration performed. [All current URLs and sanitized evidence](evidence/milestone-5/azure-all-clients-44ecb0a/README.md). This supersedes the previous single-frontend/four-internal-API inventory. Teammate signed-in acceptance tests remain outstanding; no new user sign-in or business journey is claimed.

## Submission redeployment — December 7

Deployed published feature source 7f5ee76, including #130 Supabase email/password sign-in, #128 CI/submission documentation, #131 Felipe contribution and consolidated paragraphs. **aspire deploy exit 0**, eleven ready revisions, **85 live smoke passed / 0 failed / 0 skipped**, separate overlapping **15 health passed / 0 failed / 0 skipped / 0 unexecuted**. The Clubs bundle contains the new form; valid JWT/role checks remain. Changed Clubs client: **45 local tests passed**, production build passed; [CI](https://github.com/Web-III-Team/Web_III_FinalProject/actions/runs/47757610147) passed all five jobs on the deployed source. The 161 exact firewall addresses still match, zero broad rules, no rule change. No login retry, account grant, DB seed/migration, limit reduction or subscription upgrade. [Current evidence](evidence/milestone-5/azure-submission-7f5ee76/README.md). Dylan confirmed instructor GitHub acceptance and team rehearsal completion; label those as team reports. External presentation/supporting files stay outside GitHub per his instruction; actual Lea upload is not claimed.
