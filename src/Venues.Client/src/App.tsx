import { useEffect, useState } from 'react';
import { BrowserRouter, Routes, Route, Link } from 'react-router-dom';
import { supabase } from './api/supabaseClient';
import { LoginButton } from './components/LoginButton';
import { RoomsPage } from './pages/RoomsPage';
import { BookingFormPage } from './pages/BookingFormPage';
import { BookingDetailPage } from './pages/BookingDetailPage';
import type { Session } from '@supabase/supabase-js';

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

  if (loading) return <p>Loading…</p>;

  return (
    <BrowserRouter>
      <header style={{ padding: '0.75rem 1.5rem', borderBottom: '1px solid #ddd', display: 'flex', alignItems: 'center', gap: '1rem' }}>
        <strong>Venue Booking</strong>
        <Link to="/">Rooms</Link>
        {session
          ? <button onClick={() => supabase.auth.signOut()} style={{ marginLeft: 'auto' }}>Sign Out</button>
          : <div style={{ marginLeft: 'auto' }}><LoginButton /></div>}
      </header>
      <main style={{ padding: '1.5rem' }}>
        {!session ? (
          <div>
            <p>Please sign in to view rooms and manage bookings.</p>
            <LoginButton />
          </div>
        ) : (
          <Routes>
            <Route path="/"               element={<RoomsPage />} />
            <Route path="/book"           element={<BookingFormPage />} />
            <Route path="/bookings/:id"   element={<BookingDetailPage />} />
          </Routes>
        )}
      </main>
    </BrowserRouter>
  );
}
