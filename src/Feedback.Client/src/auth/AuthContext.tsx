import { createContext, useCallback, useContext, useEffect, useState, type ReactNode } from 'react';
import type { AuthError, Session } from '@supabase/supabase-js';
import { supabase } from '../api/supabaseClient';

export type Role = 'student' | 'organizer' | 'staff' | '';
export interface Account { id: string; email: string; role: Role }
export type AuthStatus = 'loading' | 'unconfigured' | 'signed-out' | 'signed-in';

export interface SignUpResult { error?: string; needsConfirmation?: boolean }

interface AuthState {
  status: AuthStatus;
  account: Account | null;
  signIn(email: string, password: string): Promise<string | null>;
  signUp(email: string, password: string): Promise<SignUpResult>;
  signOut(): Promise<void>;
}

const AuthContext = createContext<AuthState | null>(null);

function toAccount(session: Session | null): Account | null {
  if (!session) return null;
  // user_role is set by staff in app_metadata (server-controlled), never from user-editable metadata.
  const role = session.user.app_metadata?.user_role;
  return {
    id: session.user.id,
    email: session.user.email ?? '',
    role: role === 'student' || role === 'organizer' || role === 'staff' ? role : '',
  };
}

function friendly(error: AuthError | Error): string {
  const message = error.message.toLowerCase();
  if (message.includes('invalid login credentials')) return 'That email and password don’t match an account.';
  if (message.includes('email not confirmed')) return 'Confirm your email first. Check your inbox for the link we sent.';
  if (message.includes('already registered')) return 'An account with that email already exists. Try signing in.';
  if (message.includes('password')) return error.message;
  if (message.includes('rate limit') || message.includes('too many')) return 'Too many attempts. Wait a minute and try again.';
  return 'Something went wrong. Please try again.';
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const [status, setStatus] = useState<AuthStatus>(supabase ? 'loading' : 'unconfigured');
  const [account, setAccount] = useState<Account | null>(null);

  useEffect(() => {
    if (!supabase) return;
    const apply = (session: Session | null) => {
      setAccount(toAccount(session));
      setStatus(session ? 'signed-in' : 'signed-out');
    };
    supabase.auth.getSession().then(({ data }) => apply(data.session));
    const { data: { subscription } } = supabase.auth.onAuthStateChange((_event, session) => apply(session));
    return () => subscription.unsubscribe();
  }, []);

  const signIn = useCallback(async (email: string, password: string) => {
    if (!supabase) return 'Sign-in isn’t available yet.';
    const { error } = await supabase.auth.signInWithPassword({ email: email.trim(), password });
    return error ? friendly(error) : null;
  }, []);

  const signUp = useCallback(async (email: string, password: string): Promise<SignUpResult> => {
    if (!supabase) return { error: 'Account creation isn’t available yet.' };
    const { data, error } = await supabase.auth.signUp({
      email: email.trim(),
      password,
      options: { emailRedirectTo: window.location.origin },
    });
    if (error) return { error: friendly(error) };
    // With email confirmation on, Supabase returns no session until the link is clicked.
    return { needsConfirmation: !data.session };
  }, []);

  const signOut = useCallback(async () => {
    // Local scope: signs out this device only; other devices keep their own sessions.
    await supabase?.auth.signOut({ scope: 'local' });
  }, []);

  return <AuthContext.Provider value={{ status, account, signIn, signUp, signOut }}>{children}</AuthContext.Provider>;
}

export function useAuth(): AuthState {
  const value = useContext(AuthContext);
  if (!value) throw new Error('useAuth must be used inside AuthProvider.');
  return value;
}
