import { useEffect, useState } from 'react';
import { useAuth } from './AuthProvider';
import { getAccess, type ServiceName } from '../api/http';

export default function AuthPanel({ service }: { service: ServiceName }) {
  const { configured, session, loading, error, signIn, signOut } = useAuth();
  const [access, setAccess] = useState<string | null>(null);
  const [attempt, setAttempt] = useState(0);
  const token = session?.access_token;
  useEffect(() => {
    if (!token) { setAccess(null); return; }
    const controller = new AbortController();
    setAccess('Checking your permissions…');
    getAccess(service, token, controller.signal)
      .then(data => { if (!controller.signal.aborted) setAccess('Allowed operations: ' + data.permissions.join(', ')); })
      .catch((failure: unknown) => {
        if (!controller.signal.aborted) setAccess(failure instanceof Error ? failure.message : 'Unable to check access.');
      });
    return () => controller.abort();
  }, [service, token, attempt]);
  return <section className="auth-panel" aria-label="Account">
    <p className="eyebrow">Your account</p>
    <h2>{!configured ? 'Sign-in setup pending' : session ? 'Signed in' : 'Sign in to get started'}</h2>
    <p className="muted">{!configured
      ? 'Sign-in will be available once the campus identity provider is connected. You can still check each service below.'
      : session ? 'Your API permissions are checked separately from sign-in.' : 'Use your Google or Microsoft account.'}</p>
    <div className="auth-actions">
      {session ? <button className="secondary" disabled={loading} onClick={() => void signOut()}>Sign out</button> : <>
        <button className="secondary" disabled={!configured || loading} onClick={() => void signIn('google')}>Continue with Google</button>
        <button className="secondary" disabled={!configured || loading} onClick={() => void signIn('azure')}>Continue with Microsoft</button>
      </>}
      {session && <button className="secondary" disabled={loading} onClick={() => setAttempt(value => value + 1)}>Check permissions</button>}
    </div>
    {loading && <p role="status">Connecting…</p>}
    {error && <p className="auth-error" role="alert">{error}</p>}
    {access && <p className="muted" role="status">{access}</p>}
  </section>;
}
