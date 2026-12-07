import { createClient, type SupabaseClient } from '@supabase/supabase-js';
import { setting } from '../config';

const supabaseUrl = setting('VITE_SUPABASE_URL');
const supabaseKey = setting('VITE_SUPABASE_ANON_KEY');
const usableKey = supabaseKey && !supabaseKey.startsWith('sb_secret_');

/**
 * The browser's Supabase client, or null when the public settings are missing. A missing setting shows a
 * "sign-in isn't available yet" message instead of a blank page. Only the public anon/publishable key belongs
 * here, never a service-role key.
 */
export const supabase: SupabaseClient | null =
  supabaseUrl && usableKey ? createClient(supabaseUrl, supabaseKey) : null;

/** Returns the current session's bearer token, or null if not signed in. */
export async function getAccessToken(): Promise<string | null> {
  if (!supabase) return null;
  const { data } = await supabase.auth.getSession();
  return data.session?.access_token ?? null;
}
