# M5-04 Azure hosting checkpoint

Owner: Dylan. Teammate reviewer: Jaden. December 5, 2026. This is deployment code and a runbook, **not evidence of a deployed application**.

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

From the repository root, use PowerShell 7:

```powershell
dotnet tool restore
pwsh -NoProfile -File scripts/configure-azure-secrets.ps1
pwsh -NoProfile -File scripts/configure-azure-secrets.ps1 -CheckOnly
```

The configuration helper prompts with hidden input, validates HTTPS settings and requires `SSL Mode=VerifyFull` on all seven connection strings, and writes via stdin to AppHost user-secrets outside source control. Check-only reports **setting names**, never values. This validates configuration syntax, not a TLS handshake. Do not paste credentials into chat or commit a filled JSON file.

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
