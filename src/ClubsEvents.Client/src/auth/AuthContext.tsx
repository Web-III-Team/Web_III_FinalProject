import { createContext, useCallback, useContext, useEffect, useRef, useState, type ReactNode } from 'react';
import { createClient, type Session, type SupabaseClient } from '@supabase/supabase-js';
import { isUuid, type Actor, type Role } from '../api/types';
import { setting } from '../config';

export interface AuthState {
  status: 'loading' | 'unconfigured' | 'signed-out' | 'signed-in' | 'error';
  user: Actor | null;
  error: string | null;
  signIn(provider: 'google' | 'azure'): Promise<void>;
  signInWithPassword(email: string, password: string): Promise<void>;
  signOut(): Promise<void>;
  getAccessToken(): Promise<string | null>;
}
export const AuthContext = createContext<AuthState | null>(null);
let client: SupabaseClient | null | undefined;

export function getAuthClient(): SupabaseClient | null {
  if (client !== undefined) return client;
  const url = setting('VITE_SUPABASE_URL');
  const key = setting('VITE_SUPABASE_ANON_KEY');
  if (!url || !key) return client = null;
  try {
    const parsed = new URL(url);
    if (parsed.protocol !== 'https:' || parsed.username || parsed.password || parsed.search || parsed.hash || key.startsWith('sb_secret_')) return client = null;
    client = createClient(url, key, { auth: { flowType: 'pkce', detectSessionInUrl: true, persistSession: true, autoRefreshToken: true } });
  } catch { client = null; }
  return client;
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const authClient = getAuthClient();
  const [status, setStatus] = useState<AuthState['status']>(authClient ? 'loading' : 'unconfigured');
  const [user, setUser] = useState<Actor | null>(null);
  const [error, setError] = useState<string | null>(null);
  const sequence = useRef(0);

  useEffect(() => {
    if (!authClient) return;
    let disposed = false;
    async function synchronize(session: Session | null, current: number) {
      if (disposed || current !== sequence.current) return;
      setUser(null);
      if (!session) { setStatus('signed-out'); return; }
      setStatus('loading');
      try {
        // getSession supplies tokens, not trusted permission claims. getClaims verifies the JWT.
        const { data, error: claimsError } = await authClient!.auth.getClaims(session.access_token);
        if (disposed || current !== sequence.current) return;
        const claims = data?.claims;
        if (claimsError || !claims || typeof claims.sub !== 'string' || !isUuid(claims.sub)) throw new Error('Invalid session');
        const role = typeof claims.user_role === 'string' && ['student', 'organizer', 'staff'].includes(claims.user_role) ? claims.user_role as Role : null;
        setUser({ id: claims.sub, email: typeof claims.email === 'string' ? claims.email : 'Signed-in account', role });
        setStatus('signed-in');
        setError(null);
      } catch {
        if (!disposed && current === sequence.current) { setUser(null); setStatus('error'); setError('Your session could not be verified. Please sign in again.'); }
      }
    }
    // Defer auth operations out of the subscription callback to avoid locking the SDK.
    const { data: subscription } = authClient.auth.onAuthStateChange((_event, session) => {
      const current = ++sequence.current;
      window.setTimeout(() => { if (!disposed) void synchronize(session, current); }, 0);
    });
    const initialSequence = sequence.current;
    void authClient.auth.getSession().then(({ data, error: sessionError }) => {
      if (disposed || initialSequence !== sequence.current) return;
      if (sessionError) { setStatus('error'); setError('Sign-in could not be completed. Please try again.'); }
      else void synchronize(data.session, ++sequence.current);
    }).catch(() => { if (!disposed && initialSequence === sequence.current) { setStatus('error'); setError('Sign-in could not be completed. Please try again.'); } });
    return () => { disposed = true; sequence.current++; subscription.subscription.unsubscribe(); };
  }, [authClient]);

  const signIn = useCallback(async (provider: 'google' | 'azure') => {
    if (!authClient) return;
    setError(null);
    try {
      const { error: loginError } = await authClient.auth.signInWithOAuth({ provider,
        options: { redirectTo: window.location.origin + window.location.pathname, ...(provider === 'azure' ? { scopes: 'email' } : {}) } });
      if (loginError) throw loginError;
    } catch { setError('Sign-in could not be started. Please try again.'); }
  }, [authClient]);
  const signInWithPassword = useCallback(async (email: string, password: string) => {
    if (!authClient) return;
    setError(null);
    try {
      const { error: loginError } = await authClient.auth.signInWithPassword({ email: email.trim(), password });
      if (loginError) throw loginError;
      // The auth state listener verifies the new session and resolves the user's role.
    } catch {
      setError('Could not sign in. Check your email and password and try again.');
    }
  }, [authClient]);
  const signOut = useCallback(async () => {
    if (!authClient) return;
    try {
      const { error: logoutError } = await authClient.auth.signOut({ scope: 'local' });
      if (logoutError) throw logoutError;
      sequence.current++; setUser(null); setStatus('signed-out'); setError(null);
    } catch { setError('Sign-out could not be completed. Please try again.'); }
  }, [authClient]);
  const getAccessToken = useCallback(async () => {
    if (!authClient) return null;
    const { data, error: sessionError } = await authClient.auth.getSession();
    if (sessionError || !data.session) return null;
    const { data: verified, error: verifyError } = await authClient.auth.getClaims(data.session.access_token);
    if (verifyError || !verified?.claims || typeof verified.claims.sub !== 'string' || !isUuid(verified.claims.sub)) return null;
    return data.session.access_token;
  }, [authClient]);

  return <AuthContext.Provider value={{ status, user, error, signIn, signInWithPassword, signOut, getAccessToken }}>{children}</AuthContext.Provider>;
}

export function useAuth(): AuthState {
  const state = useContext(AuthContext);
  if (!state) throw new Error('AuthProvider is required.');
  return state;
}
