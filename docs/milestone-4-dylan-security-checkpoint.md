# Dylan security checkpoint — Milestone 4

Date: November 22, 2026. Base: `dd588ef` on `feature/milestone-4-security`.
Branch: `codex/m4-dylan-security`. Work: #78, #79; implementation support for
Felipe-owned contract tests #68 and #69. This checkpoint does not close those
contract-test issues or claim peer approval.

## Approved change and result

Registration setup and Attendance session creation now pass the authenticated
caller's bearer token to Event Planning using a per-request authorization header.
The existing framework JWT validation and endpoint policies still run first.
Upstream 401/403 maps to 403 `event_access_denied`; outages, timeouts, bad JSON,
mismatched event IDs and missing status map to 503 `dependency_unavailable`.
No settings/session is saved on those failures. Valid unpublished events retain
the existing business rejection. Existing missing-event behavior is preserved.

Both named EventPlanning clients keep their five-second timeout and disable
automatic redirects. Base URLs containing credentials, query strings or fragments
are rejected. Only configured destinations are used. Both APIs now declare stable
UserSecretsId values, allowing local `dotnet user-secrets` configuration without
putting credentials into source. No real secrets were configured by this change.

## Verification

- Baseline: Registration integration 46 passed; Attendance integration 42 passed.
- Final solution build: 0 warnings, 0 errors.
- Final solution tests: 466 passed, 0 failed, 16 skipped.
- Registration integration: 61 passed, 0 skipped.
- Attendance integration: 57 passed, 0 skipped.
- New tests assert exact downstream bearer token and request path, safe exact error
  bodies, and missing persisted records after failure. Invalid-token scenarios
  cover every current business route in each service (missing, malformed, expired,
  wrong issuer, wrong audience, untrusted signature), using the real bearer handler
  with isolated test keys. Existing positive role/ownership HTTP tests still pass.
- 16 skipped tests remain PostgreSQL-dependent: historical Feedback 4, Clubs 6,
  Events 6. No live identity-provider, database or browser checks were executed.
- Frontends were not changed or retested.

## Diff review and remaining scope

Fixed: missing forwarding (F1/F2), incorrect dependency permission/error mapping,
malformed-response classification, and local user-secrets setup for these two APIs
(F7 portion). Added tests without removing or weakening existing assertions.
Service/schema boundaries and repository implementations remain unchanged.

Deferred: Felipe's provider/consumer contract suite and endpoint-wide audit remain
his work; these tests use dependency doubles and do not establish live contract
compatibility. Other APIs' F7 work remains with their owners. Profile client,
Profile cross-device tests and threat model are later Dylan checkpoints.

The existing localhost HTTP exception in dependency URL validation is not yet
restricted by environment; this remains a security-audit follow-up. No production
TLS or end-to-end integration claim is made here. User-secret values, deployment
configuration and trusted provider role issuance still require actual setup.

Human checkpoint review and Jaden's independent PR approval are pending. No merge
or direct push to either integration branch was performed for this checkpoint.
