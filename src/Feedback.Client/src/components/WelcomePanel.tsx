import { useState, type FormEvent } from 'react';
import { useAuth } from '../auth/AuthContext';

export interface WelcomeCopy {
  eyebrow: string;
  headline: [string, string];
  body: string;
  steps: [string, string, string];
  signInPrompt: string;
}

type Mode = 'sign-in' | 'create';

/**
 * Welcome screen in the Clubs & Events layout: copy on the left, account card on the right.
 * Sign in uses email and password. Create account sends a confirmation email before the account works.
 */
export function WelcomePanel({ copy }: { copy: WelcomeCopy }) {
  const { status, signIn, signUp } = useAuth();
  const [mode, setMode] = useState<Mode>('sign-in');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [confirm, setConfirm] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [sentTo, setSentTo] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  const unconfigured = status === 'unconfigured';
  const loading = status === 'loading';

  function switchMode(next: Mode) {
    setMode(next); setError(null); setPassword(''); setConfirm('');
  }

  async function submit(event: FormEvent) {
    event.preventDefault();
    setError(null);
    if (mode === 'create') {
      if (password.length < 8) { setError('Use at least 8 characters for your password.'); return; }
      if (password !== confirm) { setError('The passwords don’t match.'); return; }
    }
    setBusy(true);
    try {
      if (mode === 'sign-in') {
        const failure = await signIn(email, password);
        if (failure) setError(failure);
      } else {
        const result = await signUp(email, password);
        if (result.error) setError(result.error);
        else if (result.needsConfirmation) setSentTo(email.trim());
      }
    } finally {
      setBusy(false);
    }
  }

  return <>
    <section className="welcome-panel" aria-busy={loading}>
      <div className="welcome-copy">
        <p className="eyebrow">{copy.eyebrow}</p>
        <h2>{copy.headline[0]}<br />{copy.headline[1]}</h2>
        <p>{copy.body}</p>
        <div className="welcome-steps">{copy.steps.map((step, i) => <span key={step}><b>0{i + 1}</b>{step}</span>)}</div>
      </div>

      <div className="sign-in-panel">
        <span className="badge neutral">YOUR CAMPUS WORKSPACE</span>
        {sentTo ? <>
          <h2>Check your email</h2>
          <p>We sent a confirmation link to <strong>{sentTo}</strong>. Open it to finish creating your account, then sign in here.</p>
          <button className="button secondary" onClick={() => { setSentTo(null); switchMode('sign-in'); }}>Back to sign in</button>
        </> : <>
          <h2>{loading ? 'Checking your session…' : mode === 'sign-in' ? 'Welcome back' : 'Create your account'}</h2>
          <p>{unconfigured ? 'Sign-in isn’t available yet. Your team administrator needs to finish setup.' : mode === 'sign-in' ? copy.signInPrompt : 'Use your campus email. We’ll send a link to confirm it.'}</p>

          <div className="auth-tabs" role="tablist" aria-label="Account">
            <button type="button" role="tab" aria-selected={mode === 'sign-in'} onClick={() => switchMode('sign-in')}>Sign in</button>
            <button type="button" role="tab" aria-selected={mode === 'create'} onClick={() => switchMode('create')}>Create account</button>
          </div>

          <form className="auth-form" onSubmit={submit} noValidate={false}>
            <label className="field">Email
              <input type="email" autoComplete="email" required value={email} onChange={e => setEmail(e.target.value)} disabled={unconfigured || loading} placeholder="you@johnabbott.qc.ca" />
            </label>
            <label className="field">Password
              <input type="password" autoComplete={mode === 'sign-in' ? 'current-password' : 'new-password'} required minLength={mode === 'create' ? 8 : undefined} value={password} onChange={e => setPassword(e.target.value)} disabled={unconfigured || loading} />
              {mode === 'create' && <small>At least 8 characters.</small>}
            </label>
            {mode === 'create' && <label className="field">Confirm password
              <input type="password" autoComplete="new-password" required value={confirm} onChange={e => setConfirm(e.target.value)} disabled={unconfigured || loading} aria-invalid={confirm.length > 0 && confirm !== password} />
            </label>}
            {error && <p className="notice error" role="alert">{error}</p>}
            <button type="submit" className="button primary" disabled={unconfigured || loading || busy}>
              {busy ? (mode === 'sign-in' ? 'Signing in…' : 'Creating account…') : mode === 'sign-in' ? 'Sign in' : 'Create account'}
            </button>
          </form>
          <p className="auth-switch">{mode === 'sign-in'
            ? <>New here? <button type="button" onClick={() => switchMode('create')}>Create an account</button></>
            : <>Already have an account? <button type="button" onClick={() => switchMode('sign-in')}>Sign in</button></>}</p>
        </>}
      </div>
    </section>
  </>;
}
