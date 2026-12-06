type PublicSetting = 'VITE_SUPABASE_URL' | 'VITE_SUPABASE_PUBLISHABLE_KEY' | 'VITE_OAUTH_CLIENT_ID'
  | 'VITE_REGISTRATION_API_URL' | 'VITE_ATTENDANCE_API_URL' | 'VITE_PROFILE_API_URL';

declare global {
  interface Window { clubEventsConfig?: Partial<Record<PublicSetting, string>> }
}

export function setting(name: PublicSetting): string {
  // A production runtime configuration is authoritative, including empty values.
  // Never fall back to another environment's baked-in credentials or service URL.
  if (window.clubEventsConfig) return window.clubEventsConfig[name] ?? '';
  return import.meta.env.DEV ? import.meta.env[name] ?? '' : '';
}

export function serviceUrl(name: PublicSetting, developmentPort: number): string {
  const value = setting(name);
  if (value) return value;
  if (import.meta.env.DEV) return `http://localhost:${developmentPort}`;
  throw new Error('The service address is not configured.');
}
