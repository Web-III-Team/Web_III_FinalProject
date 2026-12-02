import { BrowserRouter, Navigate, Route, Routes, useLocation } from 'react-router-dom';
import { useAuth } from './auth/AuthContext';
import { Shell, type NavEntry, type PageHeading } from './components/Shell';
import { WelcomePanel, type WelcomeCopy } from './components/WelcomePanel';
import { RoomsPage } from './pages/RoomsPage';
import { BookingFormPage } from './pages/BookingFormPage';
import { BookingDetailPage } from './pages/BookingDetailPage';

const NAV: NavEntry[] = [
  { to: '/rooms', label: 'Rooms', icon: '⌂' },
  { to: '/book', label: 'Book', icon: '＋' },
];

const WELCOME: WelcomeCopy = {
  eyebrow: 'ROOMS. TIMES. EVENTS.',
  headline: ['The right room.', 'At the right time.'],
  body: 'Find a space on campus and reserve it for your club’s next event.',
  steps: ['Find a room', 'Pick a time', 'Book it'],
  signInPrompt: 'Sign in with your Club Events account to see rooms and manage bookings.',
};

function headingFor(path: string): { crumb: string; heading: PageHeading } {
  if (path.startsWith('/book'))
    return path.startsWith('/bookings/')
      ? { crumb: 'Booking', heading: { eyebrow: 'YOUR BOOKING', title: 'Everything in one place.', description: 'Check the details of this reservation or cancel it if plans change.' } }
      : { crumb: 'Book', heading: { eyebrow: 'PLAN AHEAD', title: 'Save a spot for your event.', description: 'Choose a room, set the time, and tell us how many people to expect.' } };
  return { crumb: 'Rooms', heading: { eyebrow: 'A PLACE TO COME TOGETHER', title: 'Find the right room.', description: 'Browse campus spaces by building and capacity, then book one for your event.' } };
}

function Workspace() {
  const { status, account } = useAuth();
  const { pathname } = useLocation();
  const signedIn = status === 'signed-in' && account;

  if (!signedIn) {
    return <Shell service="Venue Booking" nav={NAV} crumb="Welcome" heading={{ eyebrow: 'A PLACE TO COME TOGETHER', title: 'Your next event needs a home.', description: 'Sign in to browse rooms, book a space, and keep track of your reservations.' }}>
      <WelcomePanel copy={WELCOME} />
      <div className="workspace-grid introduction-grid">
        <section className="intro-card"><span className="intro-number">01 / ROOMS</span><h3>Spaces across campus.</h3><p>See every bookable room with its building and how many people it fits.</p></section>
        <section className="intro-card"><span className="intro-number">02 / BOOKINGS</span><h3>From request to confirmed.</h3><p>Organizers reserve a room for an event and can cancel if plans change.</p></section>
      </div>
    </Shell>;
  }

  const { crumb, heading } = headingFor(pathname);
  return <Shell service="Venue Booking" nav={NAV} crumb={crumb} heading={heading}>
    {!account.role
      ? <section className="panel empty-state"><h2>Your account needs access</h2><p>Your account is ready, but it doesn’t have a role yet. Contact your team administrator to get access to venue booking.</p></section>
      : <Routes>
          <Route path="/rooms" element={<RoomsPage />} />
          <Route path="/book" element={<BookingFormPage role={account.role} />} />
          <Route path="/bookings/:id" element={<BookingDetailPage role={account.role} />} />
          <Route path="*" element={<Navigate to="/rooms" replace />} />
        </Routes>}
  </Shell>;
}

export default function App() {
  return <BrowserRouter><Workspace /></BrowserRouter>;
}
