import { useEffect, useState } from 'react';
import { BrowserRouter, Routes, Route, NavLink, Navigate } from 'react-router-dom';
import { supabase } from './api/supabaseClient';
import { LoginPage } from './pages/LoginPage';
import { RoomsPage } from './pages/RoomsPage';
import { BookingFormPage } from './pages/BookingFormPage';
import { BookingDetailPage } from './pages/BookingDetailPage';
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
          <span className="topbar-service">/ Venue Booking</span>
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
          {session ? (
            <>
              <div className="nav-label">Venues</div>
              <NavLink to="/rooms" className={({ isActive }) => `nav-link ${isActive ? 'active' : ''}`}>
                Rooms
              </NavLink>
              <NavLink to="/book" className={({ isActive }) => `nav-link ${isActive ? 'active' : ''}`}>
                New booking
              </NavLink>
            </>
          ) : (
            <div className="nav-label" style={{ marginTop: '1rem' }}>Not signed in</div>
          )}
        </nav>

        {/* Main content */}
        <main className="main-content">
          <Routes>
            {!session ? (
              <>
                <Route path="/login" element={<LoginPage />} />
                <Route path="*" element={<Navigate to="/login" replace />} />
              </>
            ) : (
              <>
                <Route path="/"              element={<Navigate to="/rooms" replace />} />
                <Route path="/rooms"         element={<RoomsPage />} />
                <Route path="/book"          element={<BookingFormPage />} />
                <Route path="/bookings/:id"  element={<BookingDetailPage />} />
                <Route path="*"              element={<Navigate to="/rooms" replace />} />
              </>
            )}
          </Routes>
        </main>
      </div>
    </BrowserRouter>
  );
}
