# Local containers and PostgreSQL verification — December 5, 2026

These are actual local Docker checks, **not an Azure deployment**. Application source: `e41cd42` on `codex/m5-azure-hosting`; the new reusable test harness is committed with this record.

| Check | Result |
|---|---|
| Docker Desktop / WSL | Docker 4.101.0 installed; WSL 3.0.5 installed through administrator approval; Linux engine running |
| Frontend production image | Built successfully from Aspire-generated Dockerfile; non-root user verified |
| Seven API Linux images | All built successfully using .NET PublishContainer |
| Frontend container HTTP | 5 checks passed; fictional public configuration; no provider calls |
| Full backend with isolated PostgreSQL | 864 passed, 0 failed, 0 skipped |
| Hosted database, Azure ingress/TLS, signed-in private uploads | Unexecuted |

[Image identifiers](images.json), [frontend smoke result](frontend-smoke.json), [backend totals](postgres-tests.json).

`scripts/test-postgres-isolated.ps1` creates a PostgreSQL 17 test container, generates a temporary CA/server certificate, uses VerifyFull connections to isolated `*_test_codex` databases and provisions a separate restricted Feedback reader. The suite confirms the 16 formerly skipped PostgreSQL cases now pass. The container and certificate files were removed after the run. No hosted data was read or modified by this harness. The four Feedback SQL cases cover the preserved summary-demo repository; they do not prove the current Feedback business API's hosted persistence.

Raw build/test output stays under ignored `.artifacts/`. No passwords, connection strings, private certificate keys or subscription identifiers are included here. Backend/frontend source behavior was not changed by this prerequisite checkpoint. Cloud provisioning was rejected by automatic approval review and was not executed; user approval is still required for its stated billable and IP-lookup side effects.
