import { useEffect, useMemo, useRef, useState, type FormEvent, type ReactNode } from 'react';
import { createWorkspaceApi } from './api/client';
import type { Actor, WorkspaceApi } from './api/types';
import { useAuth } from './auth/AuthContext';
import { ClubsPage } from './features/ClubsPage';
import { EventsPage } from './features/EventsPage';

type Section = 'clubs' | 'events';
function currentSection(): Section { return window.location.hash === '#events' ? 'events' : 'clubs'; }
function Shell({ section, navigate, account, children }: {
  section: Section; navigate(section: Section): void; account?: ReactNode; children: ReactNode;
}) {
  return <div className="app-shell">
    <a className="skip-link" href="#main-content" onClick={(event) => { event.preventDefault(); document.getElementById('main-content')?.focus(); }}>Skip to workspace</a>
    <aside className="sidebar">
      <a className="brand" href="#clubs" aria-label="Club Events home"><span className="brand-mark">ce<span>.</span></span><span>Club Events<small>John Abbott College</small></span></a>
      <p className="nav-label">YOUR WORKSPACE</p>
      <nav aria-label="Workspace">
        <button type="button" className={`nav-item ${section === 'clubs' ? 'selected' : ''}`} aria-current={section === 'clubs' ? 'page' : undefined} onClick={() => navigate('clubs')}><span aria-hidden="true">◉</span>Clubs<span className="nav-arrow" aria-hidden="true">↗</span></button>
        <button type="button" className={`nav-item ${section === 'events' ? 'selected' : ''}`} aria-current={section === 'events' ? 'page' : undefined} onClick={() => navigate('events')}><span aria-hidden="true">▦</span>Events<span className="nav-arrow" aria-hidden="true">↗</span></button>
      </nav>
      <div className="sidebar-note"><span className="small-orbit" aria-hidden="true">✳</span><p>Good things start<br />with your community.</p><small>Make room for the next idea.</small></div>
      <p className="sidebar-footer">CAMPUS LIFE, CONNECTED.</p>
    </aside>
    <div className="main-shell">
      <header className="topbar"><span className="breadcrumb">Workspace <span aria-hidden="true">/</span> <strong>{section === 'clubs' ? 'Clubs' : 'Events'}</strong></span>{account || <span className="campus-tag">John Abbott · Campus life</span>}</header>
      <main id="main-content" tabIndex={-1}>
        <div className="page-heading"><div><p className="eyebrow">A PLACE TO COME TOGETHER</p><h1>{section === 'clubs' ? 'Your community starts here.' : 'Make the next thing happen.'}</h1><p className="heading-description">{section === 'clubs' ? 'Build your club, bring your organizers together, and make space for what’s next.' : 'Turn a club idea into a campus event. Plan the details, then bring it to life.'}</p></div><div className="heading-art" aria-hidden="true"><span>✳</span></div></div>
        {children}
        <footer className="workspace-footer"><span>Club Events</span><span>Built for the people who bring campus together.</span></footer>
      </main>
    </div>
  </div>;
}

function useSection() {
  const [section, setSection] = useState<Section>(currentSection);
  useEffect(() => {
    const change = () => setSection(currentSection());
    window.addEventListener('hashchange', change);
    return () => window.removeEventListener('hashchange', change);
  }, []);
  function navigate(next: Section) { window.location.hash = next; setSection(next); }
  return { section, navigate };
}

export function WorkspaceApp({ actor, api, onSignOut }: { actor: Actor; api: WorkspaceApi; onSignOut?: () => void }) {
  const { section, navigate } = useSection();
  const [selectedClub, setSelectedClub] = useState('');
  return <Shell section={section} navigate={navigate} account={<div className="account"><span className="avatar" aria-hidden="true">{actor.email.charAt(0).toUpperCase()}</span><span className="account-name">{actor.email}<small>{actor.role || 'Account access pending'}</small></span>{onSignOut && <button className="button ghost" onClick={onSignOut}>Sign out</button>}</div>}>
    {!actor.role ? <section className="panel empty-state"><h2>Your account needs access</h2><p>Contact your team administrator to get access to the club and event tools.</p></section>
      : section === 'clubs' ? <ClubsPage key={`clubs:${actor.id}:${actor.role}`} api={api} actor={actor} onUseClub={(id) => { setSelectedClub(id); navigate('events'); }} />
      : <EventsPage key={`events:${actor.id}:${actor.role}`} api={api} actor={actor} initialClubId={selectedClub} />}
  </Shell>;
}

export default function App() {
  const auth = useAuth();
  const { section, navigate } = useSection();
  const [signingIn, setSigningIn] = useState(false);
  const passwordField = useRef<HTMLInputElement>(null);
  const pending = auth.status === 'unconfigured';
  const loading = auth.status === 'loading';
  const signInDisabled = pending || loading || signingIn;
  const api = useMemo(() => { try { return createWorkspaceApi(auth.getAccessToken); } catch { return null; } }, [auth.getAccessToken]);

  async function submitPassword(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (signInDisabled) return;

    const form = new FormData(event.currentTarget);
    const email = form.get('email');
    const password = form.get('password');
    if (typeof email !== 'string' || !email.trim() || typeof password !== 'string' || !password) return;

    setSigningIn(true);
    try {
      await auth.signInWithPassword(email, password);
    } finally {
      if (passwordField.current) passwordField.current.value = '';
      setSigningIn(false);
    }
  }

  if (!api) return <Shell section={section} navigate={navigate}><section className="panel empty-state" role="alert"><h2>The workspace isn’t available yet</h2><p>Your team administrator needs to finish connecting the club and event tools.</p></section></Shell>;
  if (auth.status === 'signed-in' && auth.user) return <><WorkspaceApp key={auth.user.id + ':' + auth.user.role} actor={auth.user} api={api} onSignOut={() => void auth.signOut()} />{auth.error && <p className="global-error notice error" role="alert">{auth.error}</p>}</>;
  return <Shell section={section} navigate={navigate}>
    <section className="welcome-panel" aria-busy={loading || signingIn}>
      <div className="welcome-copy"><p className="eyebrow">CLUBS. IDEAS. PEOPLE.</p><h2>A little organization.<br />A lot of possibility.</h2><p>One workspace for your club’s organizers, event drafts, and everything that comes next.</p><div className="welcome-steps"><span><b>01</b>Find your club</span><span><b>02</b>Plan an event</span><span><b>03</b>Bring people together</span></div></div>
      <div className="sign-in-panel"><span className="badge neutral">YOUR CAMPUS WORKSPACE</span><h2>{loading ? 'Checking your session…' : 'Welcome to Club Events'}</h2><p>{pending ? 'Sign-in isn’t available yet. Your team administrator needs to finish setup.' : 'Sign in to access your clubs and events.'}</p>
        <form className="sign-in-buttons" onSubmit={(event) => void submitPassword(event)}>
          <label className="field">Email
            <input name="email" type="email" autoComplete="username" required disabled={signInDisabled} />
          </label>
          <label className="field">Password
            <input ref={passwordField} name="password" type="password" autoComplete="current-password" required disabled={signInDisabled} />
          </label>
          <button className="button primary" type="submit" disabled={signInDisabled}>{signingIn ? 'Signing in…' : 'Sign in with email'}</button>
        </form>
        <div className="sign-in-buttons"><button className="button provider" disabled={signInDisabled} onClick={() => void auth.signIn('google')}><span aria-hidden="true" className="provider-symbol">G</span>Continue with Google</button><button className="button provider" disabled={signInDisabled} onClick={() => void auth.signIn('azure')}><span aria-hidden="true" className="microsoft-symbol"><i/><i/><i/><i/></span>Continue with Microsoft</button></div>
        {auth.error && <p className="notice error" role="alert">{auth.error}</p>}
        <p className="sign-in-note">Your account permissions determine which tools you can use.</p>
      </div>
    </section>
    <div className="workspace-grid introduction-grid"><section className="intro-card"><span className="intro-number">01 / CLUBS</span><h3>A home for your club.</h3><p>Keep club details current, assign organizers, and check who’s ready to plan.</p></section><section className="intro-card"><span className="intro-number">02 / EVENTS</span><h3>From first draft to published.</h3><p>Set the details, review your plan, and publish when everything is ready.</p></section></div>
  </Shell>;
}
