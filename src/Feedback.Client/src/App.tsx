import { useEffect, useState } from 'react';
import { BrowserRouter, Routes, Route, NavLink, Navigate } from 'react-router-dom';
import { supabase } from './api/supabaseClient';
import { LoginPage } from './pages/LoginPage';
import { SubmitFeedbackPage } from './pages/SubmitFeedbackPage';
import { SummaryPage } from './pages/SummaryPage';
import type { Session } from '@supabase/supabase-js';
import './styles.css';

export default function App() {
  const [session, setSession] = useState<Session | null>(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    supabase.auth.getSession().then(({ data }) => {
      setSession(data.session);
      setLoading(false);
    });
    const { data: { subscription } } = supabase.auth.onAuthStateChange((_e, s) => setSession(s));
    return () => subscription.unsubscribe();
  }, []);

  if (loading) {
    return (
      <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'center', height: '100vh' }}>
        <div className="loading"><div className="spinner" />Loading…</div>
      </div>
    );
  }

  return (
    <BrowserRouter>
      <div className="app-shell">
        {/* Top bar */}
        <header className="topbar">
          <span className="topbar-logo">JAC Club Events</span>
          <span className="topbar-service">/ Event Feedback</span>
          <span className="topbar-spacer" />
          {session && (
            <div className="topbar-user">
              <span>{session.user.email}</span>
              <button
                className="btn btn-ghost"
                style={{ color: 'rgba(255,255,255,0.7)', borderColor: 'rgba(255,255,255,0.2)', padding: '0.3rem 0.75rem', fontSize: '0.8rem' }}
                onClick={() => supabase.auth.signOut()}
              >
                Sign out
              </button>
            </div>
          )}
        </header>

        {/* Sidebar nav */}
        <nav className="sidebar">
          <div className="nav-label">Feedback</div>
          {session && (
            <NavLink to="/submit" className={({ isActive }) => `nav-link ${isActive ? 'active' : ''}`}>
              Submit feedback
            </NavLink>
          )}
          <NavLink to="/summary" className={({ isActive }) => `nav-link ${isActive ? 'active' : ''}`}>
            Event summary
          </NavLink>
        </nav>

        {/* Main content */}
        <main className="main-content">
          <Routes>
            {!session ? (
              <>
                <Route path="/summary" element={<SummaryPage />} />
                <Route path="/login"   element={<LoginPage />} />
                <Route path="*"        element={<Navigate to="/login" replace />} />
              </>
            ) : (
              <>
                <Route path="/submit"  element={<SubmitFeedbackPage />} />
                <Route path="/summary" element={<SummaryPage />} />
                <Route path="*"        element={<Navigate to="/submit" replace />} />
              </>
            )}
          </Routes>
        </main>
      </div>
    </BrowserRouter>
  );
}
