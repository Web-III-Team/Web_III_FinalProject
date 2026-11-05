# Clubs and Events React workspace

Owner: Felipe. Work item: [#29](https://github.com/Web-III-Team/Web_III_FinalProject/issues/29). Source: `src/ClubsEvents.Client`.

## Scope and team integration

The client implements Felipe's Club Registry and Event Planning views using React, TypeScript, Vite and Supabase, matching the team's selected stack. During the live repo review, Dylan's issue #17/#18 still reported an unpushed shell/login implementation; no such source branch was available. Jaden's published feature branches use separate React clients. This client therefore stays isolated from teammates' directories. Feature components receive an actor and REST adapter through props so they can be integrated into an agreed shared shell later; this does not assign Felipe ownership of every team's frontend.

There are no backend assembly imports, direct database calls or Supabase data-table access. Supabase is used only for authentication. Node dependencies, generated bundles and browser QA outputs are excluded from Git. The committed lockfile pins the resolved dependencies.

## Local setup

Use Node.js 22 (verified with 22.18.0), npm and the .NET SDK specified by `global.json`.

```powershell
cd src/ClubsEvents.Client
npm ci
Copy-Item .env.example .env.local
npm run dev
```

The development client uses http://127.0.0.1:5175, avoiding the 5173/5174 ports in Jaden's clients. Start Clubs and Events separately using the [backend setup](clubs-events-setup.md). Vite forwards same-origin `/api/clubs/*` to Clubs at localhost:5101 and `/api/events/*` to Events at localhost:5102, removing the prefix. The browser attaches the access token to each public API request; the proxy preserves it. Server-only `CLUBS_API_TARGET` / `EVENTS_API_TARGET` override these development targets. A development proxy avoids broadening the APIs' CORS permissions.

Public `.env.local` settings:

- `VITE_SUPABASE_URL`: the actual HTTPS Supabase project URL.
- `VITE_SUPABASE_ANON_KEY`: the project's public browser anon/publishable key, never a service-role key or OAuth client secret.
- `VITE_CLUBS_API_URL` / `VITE_EVENTS_API_URL`: default relative prefixes above, or an explicitly trusted API base URL. Cross-origin deployments require HTTPS and a suitable API CORS allowlist. The adapter rejects URL credentials, query/fragment and unsafe origins; redirects do not receive tokens.

No key values are committed. Settings prefixed `VITE_` are bundled into browser JavaScript and must be public. Missing provider configuration displays unavailable sign-in with disabled provider buttons; it does not simulate authentication or turn on sample data.

## Authentication and policies

Enable both Google and Microsoft/Azure providers in the actual Supabase project. Add the exact frontend callback origins/paths to Supabase's redirect allowlist (127.0.0.1 and localhost are different origins); configure the providers' own callback URLs as documented by Supabase. The client explicitly selects authorization-code PKCE and lets the SDK detect/exchange the callback code. Microsoft sign-in requests its required `email` scope. Session restoration/refresh and local sign-out use the SDK. No provider password form or browser client secret is used.

The auth adapter uses verified `getClaims` output for the UUID subject and top-level `user_role`, not editable `user_metadata` or decoding a JWT as validation. UI permissions are conveniences; each API continues to independently validate tokens and enforce policies/ownership. Actual provider-side role issuance must grant `student`, `organizer` or `staff`; the generic `authenticated` role alone does not grant application access. The client cannot assign itself roles. User/role changes and sign-out clear mounted record views and ignore stale asynchronous completions.

References: [Supabase PKCE flow](https://supabase.com/docs/guides/auth/sessions/pkce-flow), [verified claims](https://supabase.com/docs/reference/javascript/auth-getclaims), [Microsoft sign-in](https://supabase.com/docs/guides/auth/social-sign-in/auth-azure).

Live provider configuration and Google/Microsoft login are still unverified. Automated auth tests replace the SDK transport in test modules; they do not issue tokens accepted by production.

## Feature workflows

Club views support creating a club (staff), opening one by ID (read roles), assigning organizers/changing active status (staff), and checking eligibility (read roles). “Plan an event” carries the selected club ID into the event form. The client uses lookup forms because the APIs have no listing endpoints; it does not invent a club/event directory or fictional records.

Event views support draft creation, ID lookup, owner-only draft editing, publication and cancellation with the loaded server revision. The organizer field is read-only and derived from the signed-in identity. Staff can inspect another organizer's draft but cannot edit/publish/cancel it. Students see lookup/read controls. Controls reflect current state and role; no successful UI action is shown before the server response.

Date inputs are labelled local time and convert to UTC for the API. Nonexistent local wall times during daylight-saving changes are rejected instead of silently shifted. An unchanged server schedule retains its original microsecond timestamp when other content is edited. Revision conflicts keep unsaved text and require an explicit successful reload before further writes; failed reloads cannot unlock known-stale actions. Cancellation reminds the user that room bookings/registrations are managed separately.

Validation, permission denial, missing records, conflicts, network failures and unavailable dependencies show actionable errors. Pending requests disable duplicate submissions. There is no sample repository or runtime test-login flag.

## Build, tests and hosting

```powershell
npm run build
npm test
npm run test:e2e
```

Unit/component tests use Vitest, Testing Library and isolated network/auth fixtures. Browser tests use Playwright with installed Microsoft Edge (`channel: msedge`); adjust that test configuration deliberately if using a different installed browser. QA artifacts go to `CLUB_EVENTS_TEST_OUTPUT` or a named OS temp directory, outside the repository.

The browser-only `tests/browser.html` entry supplies isolated test state and intercepted REST responses. It is not imported by the production entry and is excluded from the production bundle. Its screenshots do not demonstrate live login or real persistence. The main entry's missing-configuration state is also checked separately.

`npm run build` creates static `dist/` files. Serve them over HTTPS with SPA fallback and same-origin reverse-proxy routes for the two API prefixes, or configure trusted HTTPS API URLs and exact CORS origins. Vite development proxies are not included in the static build, and `vite preview` is not production hosting. Public settings must be available at build time. Keep team OAuth callback allowlists aligned with the deployed origin.

Remaining milestone work includes shared-shell agreement/integration, real Supabase login and role issuance, live PostgreSQL migrations/permissions/TLS, the combined team journey, project-board/report evidence and teammate PR approval.

## Verification recorded for issue #29

Verified on 2026-11-05 with Node 22.18.0 and installed Microsoft Edge:

- Production TypeScript/Vite build passed. Test-only browser fixtures and tokens are absent from `dist/`.
- All 33 Vitest unit/component tests and all 6 Playwright browser checks passed. Browser checks cover missing provider configuration, club administration, revision-conflict reload/publication, mobile student permissions, keyboard navigation and Toronto daylight-saving validation.
- Desktop and 390-pixel mobile screenshots were inspected; QA artifacts remain outside the repository.
- A smoke test started the actual Clubs/Events hosts and Vite: both proxied `/health` routes returned 200, and both proxied protected `/access` routes rejected anonymous requests with 401. This verifies proxy routing and anonymous protection, not authenticated business operations or persistence.
- Lockfile installation with `npm ci --ignore-scripts` succeeded; dependency audit reported zero vulnerabilities at verification time.
- Independent review findings were fixed: failed reloads preserve the stale-revision write lock, nonexistent local times are rejected, and the keyboard skip link preserves the selected Events view.

No backend source changed in this step. Its previous test checkpoint remains 285 passed and 16 PostgreSQL checks skipped; those skipped database checks and live OAuth flows remain outstanding.
