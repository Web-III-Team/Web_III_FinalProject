# M5-04 deployment verification checkpoint

2026-12-04. Owner Dylan; proposed reviewer Jaden. Issue #106. Base e52659e. Separate branch codex/m5-deployment-verification; no AppHost/service code changes and no cloud resource creation.

Plan: add a repository-local tool manifest pinning Aspire.Cli 17.0.0; restore and verify its version/help. Add scripts/verify-azure-health.ps1 taking an operator-supplied deployment manifest with exact source SHA, client URL, and all seven APIs classified as external/internal. Validate the entire manifest before network access: only standard HTTPS Container Apps hostnames, no userinfo/query/fragment/local URL, no missing/duplicate resources, and no URL for internal services. Request external /health and /alive without credentials, disable redirects, validate minimal service/status JSON and return nonzero on failed probes. Explicitly mark internal checks unexecuted, not healthy. Record actual results only at an operator-requested output path, separate from examples.

Add deterministic offline PowerShell tests with a mocked HTTP boundary for successful checks, HTTP failure/redirect, wrong identity/status, internal-service classification and invalid manifests. Tests must never call live Azure. Provide an example manifest labelled non-deployed and operator instructions; do not create public-urls.md or deployment-output.txt as if deployment succeeded. Record AppHost #105/Contracts #104/configuration #107 and Azure location/account/container-runtime blockers. Check the real milestone branch again before claiming readiness. Commit checkpoints and open a reviewed PR; no automatic merges or invented approvals.

Official CLI source checked: https://aspire.dev/get-started/install-cli/ and https://www.nuget.org/packages/Aspire.Cli/17.0.0 . Local tool installation is supported; template installation is not CLI installation.

Status: plan recorded; execution pending.
