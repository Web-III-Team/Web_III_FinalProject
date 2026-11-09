# Supabase-owned OAuth flow — #18

Approved direction: Dylan requested Supabase's own OAuth server, no Google or
Microsoft, and a firm $0 budget. Continue committing after each completed step.

1. Replace social sign-in with a public OIDC client using pinned oidc-client-ts.
   Use authorization code + S256 PKCE, state validation, session storage,
   callback cleanup, refresh and local sign-out. No browser client secret.
2. Add /oauth/consent as a separate authorization UI. Supabase SDK handles
   email/password authentication directly with Supabase; neither service API
   receives passwords. Keep that login session separate from the OAuth client
   token. Show validated authorization details before explicit approval/denial.
   Restrict consent redirects and client identity to this registered application.
3. Enable the free Supabase OAuth server and register only the local public
   client, redirect http://localhost:5175/oauth/callback, consent /oauth/consent.
   Keep dynamic registration disabled. No paid features, billing, or new project.
4. Build and test callback rejection, PKCE request, consent redirect validation,
   and API authorization regressions. Verify browser flow up to any genuine
   credential/user-consent handoff. Record gaps honestly; no test-account role
   assignment without an identified user. Human review and peer signoff remain.

Existing issuer/JWKS, trusted role hook, and named API policies remain applicable.
Real OAuth token audience and user_role issuance must be verified before declaring
end-to-end authentication complete. Business data persistence is a later step.

References: https://supabase.com/docs/guides/auth/oauth-server/getting-started
and https://authts.github.io/oidc-client-ts/ . OAuth server is beta, included in
all plans without a separate charge; Free-plan usage limits still apply.
