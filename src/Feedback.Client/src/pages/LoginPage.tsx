import { supabase } from '../api/supabaseClient';

export function LoginPage() {
  async function signIn(provider: 'google' | 'azure') {
    await supabase.auth.signInWithOAuth({
      provider,
      options: { redirectTo: window.location.origin },
    });
  }

  return (
    <div className="auth-wall">
      <div>
        <div className="auth-wall-title">Sign in to submit feedback</div>
        <p className="auth-wall-sub" style={{ marginTop: '0.5rem' }}>
          Students, organizers, and staff can submit event feedback after signing in. Event summaries are public.
        </p>
      </div>
      <div className="auth-buttons">
        <button className="btn btn-primary" onClick={() => signIn('google')}>
          Sign in with Google
        </button>
        <button className="btn btn-ghost" onClick={() => signIn('azure')}>
          Sign in with Microsoft
        </button>
      </div>
    </div>
  );
}
