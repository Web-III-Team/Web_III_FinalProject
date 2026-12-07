import { act, render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { actor } from './fixtures';

afterEach(() => { vi.unstubAllEnvs(); vi.doUnmock('@supabase/supabase-js'); vi.resetModules(); });

type ClaimsResult = { data: { claims: Record<string, unknown> } | null; error: Error | null };
type SessionResult = { data: { session: { access_token: string } | null }; error: Error | null };

async function authHarness(claims: Record<string, unknown> | null, configured = true,
  options: { claims?: Promise<ClaimsResult>; session?: Promise<SessionResult>; showSignInForm?: boolean; passwordError?: Error } = {}) {
  vi.resetModules();
  vi.stubEnv('VITE_SUPABASE_URL', configured ? 'https://auth.example.test' : '');
  vi.stubEnv('VITE_SUPABASE_ANON_KEY', configured ? 'public-browser-key' : '');
  let session: { access_token: string } | null = options.showSignInForm ? null : { access_token: 'session-token' };
  let onAuthChange: ((event: string, session: { access_token: string } | null) => void) | undefined;
  const signInWithOAuth = vi.fn().mockResolvedValue({ error: null });
  const signInWithPassword = vi.fn().mockImplementation(async () => {
    if (options.passwordError) return { error: options.passwordError };
    session = { access_token: 'password-session-token' };
    onAuthChange?.('SIGNED_IN', session);
    return { error: null };
  });
  const signOut = vi.fn().mockImplementation(async () => { session = null; return { error: null }; });
  const getClaims = vi.fn().mockImplementation(async () => options.claims || (claims ? { data: { claims }, error: null } : { data: null, error: new Error('invalid signature') }));
  const getSession = vi.fn().mockImplementation(async () => options.session || ({ data: { session }, error: null }));
  const createClient = vi.fn().mockReturnValue({ auth: {
    getSession,
    getClaims, signInWithOAuth, signInWithPassword, signOut,
    onAuthStateChange: vi.fn().mockImplementation((callback: typeof onAuthChange) => {
      onAuthChange = callback;
      return { data: { subscription: { unsubscribe: vi.fn() } } };
    }),
  } });
  vi.doMock('@supabase/supabase-js', () => ({ createClient }));
  const { AuthProvider, useAuth } = await import('../src/auth/AuthContext');
  function Probe() {
    const auth = useAuth();
    return <>
      <p data-testid="status">{auth.status}</p>
      <p data-testid="identity">{auth.user?.id || 'none'}</p>
      <p data-testid="role">{auth.user?.role || 'none'}</p>
      <p role="alert">{auth.error}</p>
      <button onClick={() => void auth.signIn('google')}>Google login</button>
      <button onClick={() => void auth.signIn('azure')}>Microsoft login</button>
      <button onClick={() => void auth.signOut()}>Sign out</button>
    </>;
  }
  const App = options.showSignInForm ? (await import('../src/App')).default : Probe;
  render(<AuthProvider><App /></AuthProvider>);
  return { createClient, signInWithOAuth, signInWithPassword, signOut, getClaims };
}

async function submitEmailSignIn() {
  const submit = await screen.findByRole('button', { name: 'Sign in with email' });
  await waitFor(() => expect(submit).toBeEnabled());
  const user = userEvent.setup();
  await user.type(screen.getByLabelText('Email'), actor.email);
  await user.type(screen.getByLabelText('Password'), ' demo-password ');
  await user.click(submit);
}

describe('Supabase authentication adapter', () => {
  it('signs in from the email form and opens the workspace after verifying the session', async () => {
    const mock = await authHarness({ sub: actor.id, email: actor.email, user_role: 'organizer' }, true, { showSignInForm: true });
    await submitEmailSignIn();
    expect(await screen.findByRole('button', { name: 'Sign out' })).toBeVisible();
    expect(screen.getByText('organizer')).toBeVisible();
    expect(mock.signInWithPassword).toHaveBeenCalledExactlyOnceWith({ email: actor.email, password: ' demo-password ' });
    expect(mock.getClaims).toHaveBeenCalledWith('password-session-token');
  });

  it('keeps the user signed out and clears the password when Supabase rejects sign-in', async () => {
    const mock = await authHarness(null, true, { showSignInForm: true, passwordError: new Error('Internal provider error') });
    await submitEmailSignIn();
    expect(await screen.findByRole('alert')).toHaveTextContent('Check your email and password');
    expect(screen.getByLabelText('Password')).toHaveValue('');
    expect(mock.getClaims).not.toHaveBeenCalled();
  });

  it('keeps missing setup honest without creating a client or inventing a session', async () => {
    const mock = await authHarness({ sub: actor.id, user_role: 'staff' }, false);
    expect(screen.getByTestId('status')).toHaveTextContent('unconfigured');
    expect(screen.getByTestId('identity')).toHaveTextContent('none');
    expect(mock.createClient).not.toHaveBeenCalled();
  });

  it('uses explicit PKCE and verified top-level claims, then clears identity on local sign-out', async () => {
    const mock = await authHarness({ sub: actor.id, email: actor.email, user_role: 'staff' });
    await waitFor(() => expect(screen.getByTestId('status')).toHaveTextContent('signed-in'));
    expect(mock.createClient).toHaveBeenCalledWith('https://auth.example.test', 'public-browser-key', {
      auth: { flowType: 'pkce', detectSessionInUrl: true, persistSession: true, autoRefreshToken: true },
    });
    expect(mock.getClaims).toHaveBeenCalledWith('session-token');
    expect(screen.getByTestId('identity')).toHaveTextContent(actor.id);
    expect(screen.getByTestId('role')).toHaveTextContent('staff');
    await userEvent.click(screen.getByRole('button', { name: 'Sign out' }));
    await waitFor(() => expect(screen.getByTestId('status')).toHaveTextContent('signed-out'));
    expect(screen.getByTestId('identity')).toHaveTextContent('none');
    expect(mock.signOut).toHaveBeenCalledWith({ scope: 'local' });
  });

  it('requests the actual Google and Azure providers, including Azure email scope', async () => {
    const mock = await authHarness({ sub: actor.id, user_role: 'organizer' });
    await waitFor(() => expect(screen.getByTestId('status')).toHaveTextContent('signed-in'));
    await userEvent.click(screen.getByRole('button', { name: 'Google login' }));
    await userEvent.click(screen.getByRole('button', { name: 'Microsoft login' }));
    expect(mock.signInWithOAuth).toHaveBeenNthCalledWith(1, { provider: 'google', options: { redirectTo: window.location.origin + window.location.pathname } });
    expect(mock.signInWithOAuth).toHaveBeenNthCalledWith(2, { provider: 'azure', options: { redirectTo: window.location.origin + window.location.pathname, scopes: 'email' } });
  });

  it('does not trust user_metadata for role grants', async () => {
    await authHarness({ sub: actor.id, user_metadata: { user_role: 'staff' } });
    await waitFor(() => expect(screen.getByTestId('status')).toHaveTextContent('signed-in'));
    expect(screen.getByTestId('role')).toHaveTextContent('none');
  });

  it('rejects a session whose JWT claims cannot be verified', async () => {
    await authHarness(null);
    await waitFor(() => expect(screen.getByTestId('status')).toHaveTextContent('error'));
    expect(screen.getByTestId('identity')).toHaveTextContent('none');
    expect(screen.getByRole('alert')).toHaveTextContent(/could not be verified/i);
  });

  it('does not restore an identity when an old claim verification completes after sign-out', async () => {
    let finish!: (value: ClaimsResult) => void;
    const claims = new Promise<ClaimsResult>((resolve) => { finish = resolve; });
    const mock = await authHarness(null, true, { claims });
    await waitFor(() => expect(mock.getClaims).toHaveBeenCalledWith('session-token'));
    await userEvent.click(screen.getByRole('button', { name: 'Sign out' }));
    await waitFor(() => expect(screen.getByTestId('status')).toHaveTextContent('signed-out'));
    await act(async () => finish({ data: { claims: { sub: actor.id, user_role: 'staff' } }, error: null }));
    expect(screen.getByTestId('status')).toHaveTextContent('signed-out');
    expect(screen.getByTestId('identity')).toHaveTextContent('none');
  });

  it('ignores a late initial session read after the user has signed out', async () => {
    let finish!: (value: SessionResult) => void;
    const session = new Promise<SessionResult>((resolve) => { finish = resolve; });
    const mock = await authHarness({ sub: actor.id, user_role: 'staff' }, true, { session });
    expect(screen.getByTestId('status')).toHaveTextContent('loading');
    await userEvent.click(screen.getByRole('button', { name: 'Sign out' }));
    await waitFor(() => expect(screen.getByTestId('status')).toHaveTextContent('signed-out'));
    await act(async () => finish({ data: { session: { access_token: 'old-token' } }, error: null }));
    expect(mock.getClaims).not.toHaveBeenCalled();
    expect(screen.getByTestId('status')).toHaveTextContent('signed-out');
    expect(screen.getByTestId('identity')).toHaveTextContent('none');
  });
});
