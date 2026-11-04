import { useEffect, useState } from 'react';
import { BrowserRouter, Routes, Route, Link } from 'react-router-dom';
import { supabase } from './api/supabaseClient';
import { SubmitFeedbackPage } from './pages/SubmitFeedbackPage';
import { SummaryPage } from './pages/SummaryPage';
import type { Session } from '@supabase/supabase-js';

export default function App() {
  const [session, setSession] = useState<Session | null>(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    supabase.auth.getSession().then(({ data }) => { setSession(data.session); setLoading(false); });
    const { data: { subscription } } = supabase.auth.onAuthStateChange((_e, s) => setSession(s));
    return () => subscription.unsubscribe();
  }, []);

  async function signIn(provider: 'google' | 'azure') {
    await supabase.auth.signInWithOAuth({ provider, options: { redirectTo: window.location.origin } });
  }

  if (loading) return <p>Loading…</p>;

  return (
    <BrowserRouter>
      <header style={{ padding: '0.75rem 1.5rem', borderBottom: '1px solid #ddd', display: 'flex', alignItems: 'center', gap: '1rem' }}>
        <strong>Event Feedback</strong>
        <Link to="/">Submit</Link>
        <Link to="/summary">Summary</Link>
        {session
          ? <button onClick={() => supabase.auth.signOut()} style={{ marginLeft: 'auto' }}>Sign Out</button>
          : <div style={{ marginLeft: 'auto', display: 'flex', gap: '0.5rem' }}>
              <button onClick={() => signIn('google')}>Sign in with Google</button>
              <button onClick={() => signIn('azure')}>Sign in with Microsoft</button>
            </div>}
      </header>
      <main style={{ padding: '1.5rem' }}>
        <Routes>
          <Route path="/" element={
            session
              ? <SubmitFeedbackPage />
              : <div><p>Sign in to submit feedback.</p></div>
          } />
          <Route path="/summary" element={<SummaryPage />} />
        </Routes>
      </main>
    </BrowserRouter>
  );
}
