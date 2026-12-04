# M5-04 — Azure deployment readiness

Owner Dylan; proposed reviewer Jaden. Issue #106. 2026-12-04 baseline e52659e. **Deployment not executed. No Azure resources, registry images, URLs or production-health evidence are claimed.**

## Blocking prerequisites

- #105 Felipe: AppHost is not present at the reviewed baseline. Need composed seven services, their owned databases, client, service-discovery routes and successful local aspire run.
- #104 Jaden: shared Contracts dependency for AppHost is not yet present at this baseline.
- #107 Jaden: exact secret/connection names and per-environment configuration not yet delivered. Profile uses Supabase:ServiceRoleKey (not the plan example's ServiceKey); never invent a second key name.
- Aspire CLI, Azure CLI/azd and Docker were not found on PATH in this session. .NET SDK 10.0.400 and Aspire.ProjectTemplates@17.0.0 are available. Template installation is not Aspire CLI installation or a cloud login.
- Team must agree on Azure resource group and one region, confirm an authenticated deployment context and necessary permissions privately. No group, region or subscription identity was supplied. Do not place subscription identifiers or credential values in repository/screenshots.

## Operator sequence after dependencies are ready

1. Follow the current official installation documentation for Aspire CLI and supported container runtime. Confirm dotnet --version, aspire --version and docker version. Configure Azure authentication locally, not through chat. Confirm resource group and region with the team before creating resources.
2. From src/AppHost, inspect aspire --help and aspire deploy --help for the installed version. Add the supported Azure Container Apps integration (the brief names aspire add azure-appcontainers); verify its installed API using the current docs, rather than copying an obsolete method name blindly.
3. Declare AddAzureContainerAppEnvironment("aca-env") using Aspire.Hosting.Azure.AppContainers. Coordinate with Felipe so all compute resources target the intended environment and logical names match the agreed topology. No premium/unrelated resources. External ingress only for the client/APIs the browser needs; internal calls use discovery.
4. Verify WithReference database connection names match actual consumers: Registration, Attendance, ClubsDb, EventsDb, VenuesDb, FeedbackDb, ProfileDb. A named database alone does not provision owned schemas/migrations or ensure validated TLS. Agree the migration execution and persistent storage plan before deployment.
5. Provision secret parameters locally/at deploy time, never bake them into images. Keep existing production issuer/audience/ownership checks and validated database/storage TLS; do not enable in-memory mode as a failure fallback. Check user-role provisioning for the chosen demo account.
6. Run aspire run locally, confirm resource health, and run a direct dotnet run service check. ServiceDefaults' initial host-only checks are not database-readiness proof. Obtain actual local dashboard evidence from the operator, redacted.
7. Execute aspire deploy in an interactive authenticated terminal once configuration and location are agreed. The azd up alternative is permitted by the brief if the team chooses and documents it. Do not claim a command succeeded before actual output exists.
8. Capture sanitized deployment output, Container Registry image listing, resource inventory/screenshot, public HTTPS URLs and post-deployment results. Exclude secrets, tokens, subscription identifiers and personal data from submitted artifacts; retain sensitive raw operator output privately if needed.
9. Post-deployment: fresh browser sign-in, cross-service journey, owner-only picture boundary, one meaningful invalid/denied case, public health probes, private ingress boundaries and persistent picture restart check. Use live services manually; automated unit/integration suites must remain offline/deterministic.
10. Prepare fallback recording of an actually successful Azure run and keep it on another device. Record URLs/revision, operator/date and what was verified. Never substitute localhost footage as Azure evidence.
11. After demo/grading, use the installed CLI's documented aspire destroy command or delete only the explicitly agreed disposable resource group. Confirm the target and resulting removal; never run an unscoped teardown. Record teardown date and result.

## Evidence to create only after execution

- docs/evidence/deployment-output.txt: sanitized actual deployment command output and exit result.
- docs/evidence/azure-resources.png: actual resource inventory, with sensitive identifiers hidden.
- docs/evidence/container-registry.png: actual published images.
- docs/evidence/public-urls.md: actual client/public API HTTPS URLs, source SHA, operator/date, ingress and smoke results.
- Local Aspire dashboard, post-deployment health/journey evidence, teardown note and actual Azure fallback-recording path.

Missing evidence is unexecuted, not skipped/passed. #106 stays open. M5-01 and M5-07 review PRs do not complete deployment or the required deck, personal contribution and live presentation.

References checked for this checkpoint: https://aspire.dev/deployment/azure/container-apps/ and https://aspire.dev/integrations/cloud/azure/configure-container-apps/ . This is a readiness/runbook document, not deployed infrastructure.
