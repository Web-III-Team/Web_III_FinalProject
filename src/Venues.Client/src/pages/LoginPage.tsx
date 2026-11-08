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
        <div className="auth-wall-title">Sign in to continue</div>
        <p className="auth-wall-sub" style={{ marginTop: '0.5rem' }}>
          Venue booking is restricted to authenticated users. Organizers can create and cancel bookings; all signed-in users can view rooms.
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
