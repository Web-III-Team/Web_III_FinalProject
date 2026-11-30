# Dylan Milestone 4 review checkpoint

Date: November 22, 2026. Branch: codex/m4-dylan-security.
Scope: #35, #36, #37, #78, #79, and Dylan implementation support for #68/#69.
This is agent self-review and validation evidence, not independent teammate approval.

## Review findings

| Finding | Disposition |
|---|---|
| Event Planning token-forwarding code permitted localhost HTTP outside Development/Testing. | Fixed in this checkpoint: both services now require HTTPS unless the host environment is Development/Testing and the target is loopback. Sixteen regression cases cover environment/address combinations, credentials/query rejection and no write on failure. |
| Profile backend is not merged into the shared milestone branch. | Pending dependency: local merge includes Jaden's backend through b5aef9d only. Draft PR must not merge his implementation without Felipe's independent review. Subsequent Jaden commits b55b91e are not included or verified here. |
| Profile default CORS origin 5177 differs from existing client origin 5175. | Documented configuration requirement in the cross-device procedure; live browser check pending. |
| Live two-browser sign-in, persistent storage, TLS and screenshots are missing. | Pending verification, not passed or waived. Task #58 and full #36 completion remain open. |
| Threat-model accuracy review by Jaden/Felipe and independent implementation review are missing. | Pending human gates. This self-review does not supply their approval. |

Review checked the Dylan diff, service boundaries, per-request bearer headers,
redirect rejection, safe errors/no-write tests, profile state cleanup, actual OIDC
storage-removal tests, linked-source test dependencies and solution project entries.
No separate autonomous review agent was run. No full hosted configuration or secret
history audit is claimed. Existing findings in other services remain their owners'
scope. Attendance-to-Registration's existing URL handling is not changed by this
Event Planning fix and remains subject to the all-service audit.

## Validation

- Final solution build: 0 warnings, 0 errors.
- Final solution tests: 593 passed, 0 failed, 16 PostgreSQL-dependent tests skipped.
- Registration integration 69 passed; Attendance integration 65 passed.
- Profile unit 50, integration 58, API-level journey 3 passed.
- Client's last unchanged checkpoint: build passed; 35 tests passed. No rerun of
  client tests for this backend/documentation-only review fix.
- Initial review-fix build failed because a framework-internal environment type
  was used in test fixtures; replaced it with a small IHostEnvironment fixture.
  Final build/tests passed without weakening assertions.
- git diff --check passed. No secret values configured, printed or added.

## Publication and remaining work

Publish as a draft PR into feature/milestone-4-security. The initial PR diff will
include Jaden's locally integrated Profile backend; require its separate review
and shared-branch integration before accepting this dependent work. Do not close
issues solely because these checkpoints compile or offline tests pass. No merge
is authorized or claimed by this review record.

## Latest integration status

Jaden's latest changes through b55b91e are now locally integrated and validated;
the earlier b5aef9d-only limitation is historical. The Development CORS origin
mismatch was fixed and tested. PRs #83/#84 were explicitly closed without merge
at the user's request. See [current consolidated status](milestone-4-dylan-status.md)
for 692 passing backend tests, 16 skips and remaining live/human gates.
