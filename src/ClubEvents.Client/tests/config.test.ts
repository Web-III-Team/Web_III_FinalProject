import { afterEach, expect, test, vi } from 'vitest';
import { serviceUrl, setting } from '../src/config';

afterEach(() => { delete window.clubEventsConfig; vi.unstubAllEnvs(); });

test('production runtime settings override build-time values', () => {
  vi.stubEnv('VITE_PROFILE_API_URL', 'https://old.example.test');
  window.clubEventsConfig = { VITE_PROFILE_API_URL: 'https://current.example.test' };
  expect(serviceUrl('VITE_PROFILE_API_URL', 5107)).toBe('https://current.example.test');
});

test('missing production runtime settings cannot fall back to baked values or localhost', () => {
  vi.stubEnv('DEV', false);
  vi.stubEnv('VITE_PROFILE_API_URL', 'https://old.example.test');
  window.clubEventsConfig = {};
  expect(setting('VITE_PROFILE_API_URL')).toBe('');
  expect(() => serviceUrl('VITE_PROFILE_API_URL', 5107)).toThrow('not configured');
});

test('standalone development keeps Vite settings and the explicit local default', () => {
  vi.stubEnv('DEV', true);
  vi.stubEnv('VITE_PROFILE_API_URL', '');
  expect(serviceUrl('VITE_PROFILE_API_URL', 5107)).toBe('http://localhost:5107');
  vi.stubEnv('VITE_PROFILE_API_URL', 'http://localhost:9999');
  expect(serviceUrl('VITE_PROFILE_API_URL', 5107)).toBe('http://localhost:9999');
});

test('failed runtime script load cannot use baked production settings', () => {
  vi.stubEnv('DEV', false);
  vi.stubEnv('VITE_PROFILE_API_URL', 'https://stale.example.test');
  vi.stubEnv('VITE_SUPABASE_URL', 'https://stale-identity.example.test');
  delete window.clubEventsConfig;
  expect(setting('VITE_SUPABASE_URL')).toBe('');
  expect(setting('VITE_PROFILE_API_URL')).toBe('');
  expect(() => serviceUrl('VITE_PROFILE_API_URL', 5107)).toThrow('not configured');
});
