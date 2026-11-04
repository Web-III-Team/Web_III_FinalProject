import { supabase } from '../api/supabaseClient';

export function LoginButton() {
  async function signIn(provider: 'google' | 'azure') {
    await supabase.auth.signInWithOAuth({
      provider,
      options: { redirectTo: window.location.origin },
    });
  }

  return (
    <div style={{ display: 'flex', gap: '0.75rem' }}>
      <button onClick={() => signIn('google')}>Sign in with Google</button>
      <button onClick={() => signIn('azure')}>Sign in with Microsoft</button>
    </div>
  );
}
