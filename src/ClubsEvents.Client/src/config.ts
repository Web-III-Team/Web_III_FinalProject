type PublicSetting = 'VITE_SUPABASE_URL' | 'VITE_SUPABASE_ANON_KEY' | 'VITE_CLUBS_API_URL' | 'VITE_EVENTS_API_URL';

declare global {
  interface Window { clubEventsConfig?: Partial<Record<PublicSetting, string>> }
}

/**
 * Reads a public browser setting. In production the server's /runtime-config.js is authoritative, including empty
 * values, so a deployed client never falls back to another environment's baked-in URL or key. Vite's build-time
 * values are used only by the development server.
 */
export function setting(name: PublicSetting): string {
  if (window.clubEventsConfig) return window.clubEventsConfig[name] ?? '';
  return import.meta.env.DEV ? (import.meta.env[name] as string | undefined)?.trim() ?? '' : '';
}

/** A service base URL: the configured value, the standalone development default, or an error in production. */
export function serviceUrl(name: PublicSetting, developmentDefault: string): string {
  const value = setting(name);
  if (value) return value.endsWith('/') ? value.slice(0, -1) : value;
  if (import.meta.env.DEV) return developmentDefault;
  throw new Error('The service address is not configured.');
}
