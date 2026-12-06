import { afterEach, expect, test, vi } from 'vitest';
import { serviceUrl, setting } from '../src/config';

afterEach(() => { delete window.clubEventsConfig; vi.unstubAllEnvs(); });

test('production runtime settings override build-time values', () => {
  vi.stubEnv('VITE_VENUES_API_URL', 'https://old.example.test');
  window.clubEventsConfig = { VITE_VENUES_API_URL: 'https://current.example.test/' };
  expect(setting('VITE_VENUES_API_URL')).toBe('https://current.example.test/');
  expect(serviceUrl('VITE_VENUES_API_URL', 'http://localhost:5003')).toBe('https://current.example.test');
});

test('missing production runtime settings cannot fall back to baked values or the development default', () => {
  vi.stubEnv('DEV', false);
  vi.stubEnv('VITE_VENUES_API_URL', 'https://old.example.test');
  window.clubEventsConfig = {};
  expect(setting('VITE_VENUES_API_URL')).toBe('');
  expect(() => serviceUrl('VITE_VENUES_API_URL', 'http://localhost:5003')).toThrow('not configured');
});

test('standalone development keeps Vite settings and the local default', () => {
  vi.stubEnv('DEV', true);
  vi.stubEnv('VITE_VENUES_API_URL', '');
  expect(serviceUrl('VITE_VENUES_API_URL', 'http://localhost:5003')).toBe('http://localhost:5003');
  vi.stubEnv('VITE_VENUES_API_URL', 'http://localhost:9999');
  expect(serviceUrl('VITE_VENUES_API_URL', 'http://localhost:5003')).toBe('http://localhost:9999');
});

test('a failed runtime script load cannot use baked production settings', () => {
  vi.stubEnv('DEV', false);
  vi.stubEnv('VITE_SUPABASE_URL', 'https://stale-identity.example.test');
  vi.stubEnv('VITE_SUPABASE_ANON_KEY', 'sb_publishable_stale');
  delete window.clubEventsConfig;
  expect(setting('VITE_SUPABASE_URL')).toBe('');
  expect(setting('VITE_SUPABASE_ANON_KEY')).toBe('');
});
