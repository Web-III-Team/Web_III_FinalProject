import { createClient } from '@supabase/supabase-js';

const url = import.meta.env.VITE_SUPABASE_URL?.trim();
const key = import.meta.env.VITE_SUPABASE_PUBLISHABLE_KEY?.trim();
function validConfig(): boolean {
  if (!url || !key?.startsWith('sb_publishable_')) return false;
  try { return new URL(url).protocol === 'https:'; } catch { return false; }
}
export const authConfigured = validConfig();
export const authClient = authConfigured ? createClient(url!, key!, {
  auth: { flowType: 'pkce', detectSessionInUrl: false, persistSession: true, autoRefreshToken: true },
}) : null;

// StrictMode can mount twice. A callback code must be exchanged only once.
let initialization: Promise<void> | undefined;
export function initializeAuth(): Promise<void> {
  return initialization ??= completeCallback();
}
async function completeCallback(): Promise<void> {
  if (!authClient) return;
  const callback = new URL(window.location.href);
  const code = callback.searchParams.get('code');
  const denied = callback.searchParams.has('error');
  if (!code && !denied) return;
  for (const name of ['code', 'error', 'error_code', 'error_description']) callback.searchParams.delete(name);
  window.history.replaceState({}, '', callback.pathname + callback.search + callback.hash);
  if (denied) throw new Error('Sign-in was cancelled or could not be completed. Please try again.');
  const { error } = await authClient.auth.exchangeCodeForSession(code!);
  if (error) throw new Error('The sign-in link could not be verified. Start sign-in again.');
}
