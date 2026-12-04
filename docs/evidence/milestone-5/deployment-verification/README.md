# Deployment tooling/verifier evidence — 2026-12-04

Scope: preparation for #106 only. **No Azure deployment occurred.** No real deployment-output.txt, public-urls.md or Azure screenshots are manufactured by this checkpoint.

| Check | Result / evidence |
|---|---|
| dotnet tool restore | Passed; tool-restore.txt. Existing EF tool preserved |
| dotnet aspire --version | Passed; aspire-version.txt, pinned 17.0.0 |
| dotnet aspire deploy --help | Help only; deploy-help.txt. Not a deployment |
| pwsh -NoProfile -File scripts/test-azure-health-verifier.ps1 | 24 passed, 0 failed, 0 skipped; offline-test-results.json |
| Live Azure HTTP checks | 0 executed; no real URLs/configuration |
| AppHost / Docker composition | Unexecuted; dependency/runtime absent at checked baseline |
| Sign-in / persistence / production TLS / private ingress / registry / teardown | Unexecuted; not covered by mocks |

Tests replace the HTTP boundary; successes and failures in the fixtures are expected script-test scenarios, not real endpoint results. Temporary mock output is removed, and only a clearly scoped offline summary is committed. Normal CLR/SDK/backend/client tests were not rerun for this tooling-only change; no application source or package references were changed. Local tool restore is verified instead.

Historical CLI help first attempted without elevated filesystem access reported a log-directory permission warning; captured version/help here were run with normal required access. No Azure account details were read. The full project dependencies, location decision and operator steps are in docs/milestone-5-deployment-verification.md. User states resource group/region not yet agreed; both remain pending.
