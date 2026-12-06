import { createClient } from '@supabase/supabase-js';
import { UserManager, WebStorageStateStore } from 'oidc-client-ts';
import { setting } from '../config';

const url = setting('VITE_SUPABASE_URL').trim();
const key = setting('VITE_SUPABASE_PUBLISHABLE_KEY').trim();
function validConfig(): boolean {
  if (!url || !key?.startsWith('sb_publishable_')) return false;
  try { return new URL(url).protocol === 'https:'; } catch { return false; }
}
export const oauthClientId = setting('VITE_OAUTH_CLIENT_ID').trim();
export const callbackUrl = window.location.origin + '/oauth/callback';
export const authConfigured = validConfig() && !!oauthClientId;
// Authorization UI session only: never forward this token to our APIs.
export const authClient = validConfig() ? createClient(url!, key!, {
  auth: { storageKey: 'club-events-authorization', storage: window.sessionStorage,
    detectSessionInUrl: false, persistSession: true, autoRefreshToken: true },
}) : null;

export const userManager = authConfigured ? new UserManager({
  authority: url! + '/auth/v1', client_id: oauthClientId!, redirect_uri: callbackUrl,
  response_type: 'code', scope: 'openid email profile', disablePKCE: false,
  userStore: new WebStorageStateStore({ store: window.sessionStorage }),
  stateStore: new WebStorageStateStore({ store: window.sessionStorage }),
  automaticSilentRenew: true, loadUserInfo: false, monitorSession: false,
}) : null;

// StrictMode can mount twice. A callback code must be exchanged only once.
let initialization: Promise<void> | undefined;
export function initializeAuth(): Promise<void> {
  return initialization ??= completeCallback();
}
async function completeCallback(): Promise<void> {
  if (window.location.pathname !== '/oauth/callback') return;
  try {
    if (!userManager) throw new Error('Sign-in is not configured.');
    await userManager.signinRedirectCallback();
  } finally { window.history.replaceState({}, '', '/'); }
}
