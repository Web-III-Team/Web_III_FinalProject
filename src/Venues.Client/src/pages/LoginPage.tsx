import { useState } from 'react';
import { supabase } from '../api/supabaseClient';

export function LoginPage() {
  const [email, setEmail] = useState('');
  const [sent, setSent]   = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(false);

  async function handleMagicLink(e: React.FormEvent) {
    e.preventDefault();
    setError(null);
    setLoading(true);
    const { error } = await supabase.auth.signInWithOtp({
      email,
      options: { emailRedirectTo: window.location.origin },
    });
    if (error) setError(error.message);
    else setSent(true);
    setLoading(false);
  }

  async function signInWithOAuth(provider: 'google' | 'azure') {
    await supabase.auth.signInWithOAuth({
      provider,
      options: { redirectTo: window.location.origin },
    });
  }

  if (sent) {
    return (
      <div className="auth-wall">
        <div className="success-icon" style={{ width: 44, height: 44, background: 'var(--blue-dim)', borderRadius: '50%', display: 'flex', alignItems: 'center', justifyContent: 'center', fontSize: '1.25rem' }}>✉️</div>
        <div>
          <div className="auth-wall-title">Check your email</div>
          <p className="auth-wall-sub" style={{ marginTop: '0.5rem' }}>
            We sent a sign-in link to <strong>{email}</strong>. Click it to continue.
          </p>
        </div>
        <button className="btn btn-ghost" onClick={() => { setSent(false); setEmail(''); }}>
          Use a different email
        </button>
      </div>
    );
  }

  return (
    <div className="auth-wall">
      <div>
        <div className="auth-wall-title">Sign in to continue</div>
        <p className="auth-wall-sub" style={{ marginTop: '0.5rem' }}>
          Venue booking is restricted to authenticated users. Organizers can create and cancel bookings; all signed-in users can view rooms.
        </p>
      </div>

      <form onSubmit={handleMagicLink} style={{ display: 'flex', flexDirection: 'column', gap: '0.75rem', width: '100%', maxWidth: 320 }}>
        {error && <div className="alert alert-error">{error}</div>}
        <div className="field">
          <label htmlFor="email">Email address</label>
          <input
            id="email"
            type="email"
            value={email}
            onChange={e => setEmail(e.target.value)}
            placeholder="you@example.com"
            required
          />
        </div>
        <button type="submit" className="btn btn-primary" disabled={loading}>
          {loading ? 'Sending…' : 'Send sign-in link'}
        </button>
      </form>

      <div style={{ display: 'flex', alignItems: 'center', gap: '0.75rem', width: '100%', maxWidth: 320 }}>
        <div style={{ flex: 1, height: 1, background: 'var(--border)' }} />
        <span style={{ fontSize: '0.75rem', color: 'var(--muted)' }}>or</span>
        <div style={{ flex: 1, height: 1, background: 'var(--border)' }} />
      </div>

      <div className="auth-buttons">
        <button className="btn btn-ghost" onClick={() => signInWithOAuth('google')}>
          Sign in with Google
        </button>
        <button className="btn btn-ghost" onClick={() => signInWithOAuth('azure')}>
          Sign in with Microsoft
        </button>
      </div>
    </div>
  );
}
