import { useEffect, useState, type FormEvent } from 'react';
import type { OAuthAuthorizationDetails } from '@supabase/supabase-js';
import { authClient, callbackUrl, oauthClientId } from './client';
import { safeCallback } from './consentGuard';

export default function ConsentPage() {
  const authorizationId = new URLSearchParams(window.location.search).get('authorization_id');
  const [signedIn, setSignedIn] = useState(false);
  const [details, setDetails] = useState<OAuthAuthorizationDetails | null>(null);
  const [busy, setBusy] = useState(true);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => {
    let active = true;
    if (!authClient || !authorizationId || !oauthClientId) {
      setError('This sign-in request is incomplete. Return home and start sign-in again.');
      setBusy(false); return;
    }
    authClient.auth.getUser().then(async ({ data }) => {
      if (!active) return;
      setSignedIn(!!data.user);
      if (!data.user) return;
      const result = await authClient!.auth.oauth.getAuthorizationDetails(authorizationId);
      if (!active) return;
      if (result.error || !result.data) throw new Error('This request expired. Start sign-in again.');
      if ('redirect_url' in result.data) {
        window.location.assign(safeCallback(result.data.redirect_url, callbackUrl)); return;
      }
      if (result.data.client.id !== oauthClientId || result.data.redirect_uri !== callbackUrl)
        throw new Error('This application is not recognized.');
      setDetails(result.data);
    }).catch((e: unknown) => {
      if (active) setError(e instanceof Error ? e.message : 'Unable to load sign-in.');
    }).finally(() => { if (active) setBusy(false); });
    return () => { active = false; };
  }, [authorizationId, signedIn]);
  async function login(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!authClient) return;
    const form = event.currentTarget;
    const fields = new FormData(form);
    setBusy(true); setError(null);
    try {
      const { error: failure } = await authClient.auth.signInWithPassword({
        email: String(fields.get('email')), password: String(fields.get('password')),
      });
      form.reset();
      if (failure) throw new Error('Sign-in failed. Check your email and password.');
      setSignedIn(true);
    } catch (e) { setError(e instanceof Error ? e.message : 'Sign-in failed.'); }
    finally { setBusy(false); }
  }
  async function decide(approve: boolean) {
    if (!authClient || !authorizationId || !details) return;
    setBusy(true); setError(null);
    try {
      const result = approve
        ? await authClient.auth.oauth.approveAuthorization(authorizationId, { skipBrowserRedirect: true })
        : await authClient.auth.oauth.denyAuthorization(authorizationId, { skipBrowserRedirect: true });
      if (result.error || !result.data) throw new Error('Unable to complete your choice. Start again.');
      window.location.assign(safeCallback(result.data.redirect_url, callbackUrl));
    } catch (e) { setError(e instanceof Error ? e.message : 'Unable to continue.'); setBusy(false); }
  }
  return <main className="app"><section className="auth-panel" aria-label="Club Events sign-in">
    <p className="eyebrow">Club Events account</p>
    <h1>{signedIn ? 'Allow Club Events to sign you in?' : 'Sign in to Club Events'}</h1>
    {!signedIn && authorizationId && authClient && oauthClientId && <form onSubmit={event => void login(event)}>
      <label>Email<input name="email" type="email" autoComplete="username" required disabled={busy} /></label>
      <label>Password<input name="password" type="password" autoComplete="current-password" required disabled={busy} /></label>
      <button className="secondary" disabled={busy}>Sign in</button>
      <p className="muted">Use the account created for this project. No Google or Microsoft account is needed.</p>
    </form>}
    {details && <>
      <p>Signed in as {details.user.email}.</p>
      <p>{details.client.name} requests access to: {details.scope}.</p>
      <p className="muted">Service permissions depend on the role assigned to your account.</p>
      <div className="auth-actions">
        <button className="secondary" disabled={busy} onClick={() => void decide(true)}>Allow</button>
        <button className="secondary" disabled={busy} onClick={() => void decide(false)}>Deny</button>
      </div>
    </>}
    {busy && <p role="status">Connecting…</p>}
    {error && <p role="alert" className="auth-error">{error}</p>}
    <p><a href="/">Return home</a></p>
  </section></main>;
}

