import { createContext, useContext, useEffect, useState, type ReactNode } from 'react';
import type { User } from 'oidc-client-ts';
import { authClient, authConfigured, initializeAuth, userManager } from './client';

type AuthState = {
  session: User | null;
  loading: boolean;
  configured: boolean;
  error: string | null;
  signIn: () => Promise<void>;
  signOut: () => Promise<void>;
};
const AuthContext = createContext<AuthState | undefined>(undefined);
export function AuthProvider({ children }: { children: ReactNode }) {
  const [session, setSession] = useState<User | null>(null);
  const [loading, setLoading] = useState(authConfigured);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => {
    const manager = userManager;
    if (!manager) return;
    let active = true;
    const loaded = (user: User) => { if (active) setSession(user.expired ? null : user); };
    const cleared = () => { if (active) setSession(null); };
    const failed = () => {
      if (active) { setSession(null); setError('Your session expired. Please sign in again.'); }
    };
    manager.events.addUserLoaded(loaded);
    manager.events.addUserUnloaded(cleared);
    manager.events.addAccessTokenExpired(cleared);
    manager.events.addSilentRenewError(failed);
    initializeAuth().then(() => manager.getUser()).then(user => {
      if (active) setSession(user && !user.expired ? user : null);
    }).catch(() => {
      if (active) setError('Sign-in could not be verified or was cancelled. Please start again.');
    }).finally(() => { if (active) setLoading(false); });
    return () => {
      active = false;
      manager.events.removeUserLoaded(loaded);
      manager.events.removeUserUnloaded(cleared);
      manager.events.removeAccessTokenExpired(cleared);
      manager.events.removeSilentRenewError(failed);
    };
  }, []);
  async function signIn() {
    if (!userManager || loading) return;
    setLoading(true); setError(null);
    try { userManager.startSilentRenew(); await userManager.signinRedirect(); }
    catch { setError('Unable to start sign-in. Please try again.'); setLoading(false); }
  }
  async function signOut() {
    if (!userManager || loading) return;
    setLoading(true); setError(null);
    try {
      userManager.stopSilentRenew();
      await userManager.removeUser();
      setSession(null);
      const result = await authClient?.auth.signOut({ scope: 'local' });
      if (result?.error) throw result.error;
    } catch { setError('Application signed out. The login session could not be cleared; please retry.'); }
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
