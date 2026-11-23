import { beforeEach, afterEach, expect, it, vi } from 'vitest';
import { getProfile } from '../src/features/profile/profileApi';
const id = '11111111-1111-4111-8111-111111111111';
beforeEach(() => { vi.stubGlobal('fetch', vi.fn()); });
afterEach(() => { vi.unstubAllGlobals(); vi.unstubAllEnvs(); });
it.each(['http://remote.example', 'https://user:password@example.com', 'https://example.com?token=x', 'https://example.com#x'])('rejects unsafe configured address %s', async url => {
  vi.stubEnv('VITE_PROFILE_API_URL', url);
  await expect(getProfile(id, 'secret-token', new AbortController().signal)).rejects.toThrow();
  expect(fetch).not.toHaveBeenCalled();
});
it('rejects nonlocal HTTP outside development', async () => {
  vi.stubEnv('DEV', false); vi.stubEnv('VITE_PROFILE_API_URL', 'http://localhost:5107');
  await expect(getProfile(id, 'token', new AbortController().signal)).rejects.toThrow(); expect(fetch).not.toHaveBeenCalled();
});
