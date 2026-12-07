# Submission redeployment — December 7, 2026

Source: **7f5ee7689d3f23ac1586ee1f34cad278d5ad7159**, already published on `feature/milestone-5-aspire-azure`. Includes merged #128 submission/CI documentation, #130 real Supabase email/password sign-in, #131 Felipe contribution, and the updated consolidated contribution paragraphs. `aspire deploy` completed with exit 0. All four frontends and seven APIs have ready revisions in the existing Standard Azure environment.

- `deployment-manifest.json`: actual source revision and all current HTTPS URLs.
- `apps.json`: eleven ready application revisions, deployed images and HTTPS ingress.
- `live-smoke.json`: **85 passed, 0 failed, 0 skipped**, covering runtime settings, bundles, page routes, CORS, protected operations and public Feedback contracts. No sign-in credentials used.
- `public-health.json`: separate overlapping host probes, **15 passed, 0 failed, 0 skipped, 0 unexecuted**. Do not add these to the smoke count as unique business tests.
- `clubs-signin-bundle.json`: the live Clubs bundle includes the new email/password form. Provider password authentication retains JWT claim/role checks; it is not an authentication bypass. Live login was not retried in this redeployment.
- `ci.json`: all five jobs passed on the deployed source, [CI run](https://github.com/Web-III-Team/Web_III_FinalProject/actions/runs/47757610147). CI has no PostgreSQL and its configured database tests can skip; do not confuse CI with the earlier local isolated-PostgreSQL run.
- `firewall.json`: 161 existing exact addresses still match API egress, zero broad allow rules, no rule changes.
- `deployment-output.txt`: sanitized command/result summary; raw logs stay ignored/private.

The changed Clubs client passed **45 local tests** (3 Node and 42 Vitest), 0 failed, and its production build passed. Other application source was unchanged from the prior published run; older 886-backend/98-client totals remain historical at their documented revision, not relabeled as fresh local tests.

Dylan reports the team completed its signed-in Azure rehearsal and the instructor accepted GitHub PRs. Those are team-provided confirmations, not an independent rerun here. Presentation and other submission materials are held externally per the team's instruction; this repository does not claim an inspected recording path, actual Lea upload or before-class submission timestamp. See [submission](../../../milestone-5-submission.md) and [demo script](../../../milestone-5-demo-script.md).

No database migrations/seeds, new account roles, sign-in retries, rate-limit reductions, firewall expansion or subscription upgrade occurred in this redeployment. Existing private storage and database ownership/TLS remain in place. Teardown after grading remains the team's responsibility.

The actual complete CLI output, with credentials/account identifiers redacted, is in deployment-output-sanitized.txt. [Convenient public URL index](../../public-urls.md) is also available; external screenshots/presentation files remain team-held per instruction.
