import { beforeEach, afterEach, expect, it, vi } from 'vitest';
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react';
import { User, UserManager, WebStorageStateStore } from 'oidc-client-ts';
const clients = vi.hoisted(() => ({ userManager: null as UserManager | null, signOut: vi.fn() }));
vi.mock('../src/auth/client', () => ({
  get userManager() { return clients.userManager; }, authConfigured: true,
  initializeAuth: async () => {}, authClient: { auth: { signOut: clients.signOut } },
}));
import { AuthProvider, useAuth } from '../src/auth/AuthProvider';
function Account() {
  const auth = useAuth();
  return <><p>{auth.loading ? 'Loading' : auth.session ? 'Active session' : 'Signed out'}</p>
    <button disabled={auth.loading} onClick={() => void auth.signOut()}>Sign out</button></>;
}
beforeEach(async () => {
  window.sessionStorage.clear(); window.localStorage.clear(); clients.signOut.mockReset();
  clients.signOut.mockResolvedValue({ error: null });
  clients.userManager = new UserManager({ authority: 'https://issuer.example.test', client_id: 'test-client',
    redirect_uri: 'http://localhost:5175/oauth/callback', automaticSilentRenew: false,
    userStore: new WebStorageStateStore({ store: window.sessionStorage }) });
  await clients.userManager.storeUser(new User({ access_token: 'private-test-token', refresh_token: 'private-refresh',
    token_type: 'Bearer', profile: { sub: '11111111-1111-4111-8111-111111111111', iss: 'https://issuer.example.test', aud: 'test-client', exp: 9999999999, iat: 1 }, expires_at: 9999999999 }));
});
afterEach(() => { cleanup(); clients.userManager?.stopSilentRenew(); window.sessionStorage.clear(); });
it('removes the actual OIDC stored session and signs out only this device', async () => {
  render(<AuthProvider><Account /></AuthProvider>); await screen.findByText('Active session');
  expect(JSON.stringify(window.sessionStorage)).toContain('private-test-token');
  fireEvent.click(screen.getByRole('button', { name: 'Sign out' }));
  await screen.findByText('Signed out');
  expect(await clients.userManager!.getUser()).toBeNull();
  expect(JSON.stringify(window.sessionStorage)).not.toContain('private-test-token');
  expect(JSON.stringify(window.localStorage)).not.toContain('private-test-token');
  expect(clients.signOut).toHaveBeenCalledWith({ scope: 'local' });
});
it('keeps application access cleared even when provider sign-out fails', async () => {
  clients.signOut.mockResolvedValue({ error: new Error('provider offline') });
  render(<AuthProvider><Account /></AuthProvider>); await screen.findByText('Active session');
  fireEvent.click(screen.getByRole('button', { name: 'Sign out' }));
  await waitFor(() => expect(screen.getByText('Signed out')).toBeTruthy());
  expect(await clients.userManager!.getUser()).toBeNull();
});
