import { afterEach, expect, test, vi } from 'vitest';
import { serviceUrl, setting } from '../src/config';

import { defaultApiBases } from '../src/api/client';

test('development keeps the Vite proxy paths unless URLs are set', () => {
  vi.stubEnv('DEV', true);
  vi.stubEnv('VITE_CLUBS_API_URL', '');
  vi.stubEnv('VITE_EVENTS_API_URL', '');
  expect(defaultApiBases()).toEqual({ clubs: '/api/clubs', events: '/api/events' });
});

test('production uses the runtime Clubs and Events URLs', () => {
  vi.stubEnv('DEV', false);
  window.clubEventsConfig = { VITE_CLUBS_API_URL: 'https://clubs.example.test', VITE_EVENTS_API_URL: 'https://events.example.test' };
  expect(defaultApiBases()).toEqual({ clubs: 'https://clubs.example.test', events: 'https://events.example.test' });
});

test('production without runtime URLs fails instead of calling same-origin proxy paths', () => {
  vi.stubEnv('DEV', false);
  window.clubEventsConfig = { VITE_CLUBS_API_URL: 'https://clubs.example.test' };
  expect(() => defaultApiBases()).toThrow('not configured');
});

afterEach(() => { delete window.clubEventsConfig; vi.unstubAllEnvs(); });

test('production runtime settings override build-time values', () => {
  vi.stubEnv('VITE_CLUBS_API_URL', 'https://old.example.test');
  window.clubEventsConfig = { VITE_CLUBS_API_URL: 'https://current.example.test/' };
  expect(setting('VITE_CLUBS_API_URL')).toBe('https://current.example.test/');
  expect(serviceUrl('VITE_CLUBS_API_URL', '/api/clubs')).toBe('https://current.example.test');
});

test('missing production runtime settings cannot fall back to baked values or the development default', () => {
  vi.stubEnv('DEV', false);
  vi.stubEnv('VITE_CLUBS_API_URL', 'https://old.example.test');
  window.clubEventsConfig = {};
  expect(setting('VITE_CLUBS_API_URL')).toBe('');
  expect(() => serviceUrl('VITE_CLUBS_API_URL', '/api/clubs')).toThrow('not configured');
});

test('standalone development keeps Vite settings and the local default', () => {
  vi.stubEnv('DEV', true);
  vi.stubEnv('VITE_CLUBS_API_URL', '');
  expect(serviceUrl('VITE_CLUBS_API_URL', '/api/clubs')).toBe('/api/clubs');
  vi.stubEnv('VITE_CLUBS_API_URL', 'http://localhost:9999');
  expect(serviceUrl('VITE_CLUBS_API_URL', '/api/clubs')).toBe('http://localhost:9999');
});

test('a failed runtime script load cannot use baked production settings', () => {
  vi.stubEnv('DEV', false);
  vi.stubEnv('VITE_SUPABASE_URL', 'https://stale-identity.example.test');
  vi.stubEnv('VITE_SUPABASE_ANON_KEY', 'sb_publishable_stale');
  delete window.clubEventsConfig;
  expect(setting('VITE_SUPABASE_URL')).toBe('');
  expect(setting('VITE_SUPABASE_ANON_KEY')).toBe('');
});
