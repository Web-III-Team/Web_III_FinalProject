import { createContext, useContext, useEffect, useState, type ReactNode } from 'react';
import type { Session } from '@supabase/supabase-js';
import { authClient, authConfigured, initializeAuth } from './client';

type AuthState = {
  session: Session | null;
  loading: boolean;
  configured: boolean;
  error: string | null;
  signIn: (provider: 'google' | 'azure') => Promise<void>;
  signOut: () => Promise<void>;
};
const AuthContext = createContext<AuthState | undefined>(undefined);

export function AuthProvider({ children }: { children: ReactNode }) {
  const [session, setSession] = useState<Session | null>(null);
  const [loading, setLoading] = useState(authConfigured);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => {
    const client = authClient;
    if (!client) return;
    let active = true;
    const { data: { subscription } } = client.auth.onAuthStateChange((_, nextSession) => {
      if (active) setSession(nextSession);
    });
    initializeAuth()
      .then(() => client.auth.getSession())
      .then(({ data, error: sessionError }) => {
        if (!active) return;
        if (sessionError) throw new Error('Your session could not be restored. Please sign in again.');
        setSession(data.session);
      })
      .catch((failure: unknown) => { if (active) setError(failure instanceof Error ? failure.message : 'Sign-in failed.'); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; subscription.unsubscribe(); };
  }, []);

  async function signIn(provider: 'google' | 'azure') {
    if (!authClient || loading) return;
    setLoading(true);
    setError(null);
    try {
      const { error: failure } = await authClient.auth.signInWithOAuth({
        provider,
        options: {
          redirectTo: window.location.origin + '/',
          ...(provider === 'azure' ? { scopes: 'email' } : {}),
        },
      });
      if (failure) setError('Sign-in could not be started. Check the provider setup and try again.');
    } catch { setError('Unable to reach sign-in. Please try again.'); }
    finally { setLoading(false); }
  }
  async function signOut() {
    if (!authClient || loading) return;
    setLoading(true);
    setError(null);
    try {
      const { error: failure } = await authClient.auth.signOut({ scope: 'local' });
      if (failure) setError('Sign-out failed. Please try again.');
      else setSession(null);
    } catch { setError('Sign-out failed. Please try again.'); }
    finally { setLoading(false); }
  }
  return <AuthContext.Provider value={{ session, loading, configured: authConfigured, error, signIn, signOut }}>
    {children}
  </AuthContext.Provider>;
}
export function useAuth(): AuthState {
  const context = useContext(AuthContext);
  if (!context) throw new Error('useAuth must be used inside AuthProvider.');
  return context;
}
