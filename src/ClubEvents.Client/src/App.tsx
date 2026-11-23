import { useState } from 'react';
import RegistrationPage from './features/registration/RegistrationPage';
import AttendancePage from './features/attendance/AttendancePage';
import ProfilePage from './features/profile/ProfilePage';
import AuthPanel from './auth/AuthPanel';

export default function App() {
  const [page, setPage] = useState<'registration' | 'attendance' | 'profile'>('registration');
  return <div className="app">
    <a className="skip-link" href="#main">Skip to content</a>
    <header>
      <a className="brand" href="/" aria-label="Club Events home"><span className="brand-mark" aria-hidden="true">CE</span><span>Club Events<small>John Abbott</small></span></a>
      <span className="preview-label">Development preview</span>
    </header>
    <div className="layout">
      <nav aria-label="Service navigation">
        <p className="eyebrow">Your event journey</p>
        <button aria-current={page === 'registration' ? 'page' : undefined} onClick={() => setPage('registration')}><span>01</span> Registration</button>
        <button aria-current={page === 'attendance' ? 'page' : undefined} onClick={() => setPage('attendance')}><span>02</span> Attendance</button>
        <button aria-current={page === 'profile' ? 'page' : undefined} onClick={() => setPage('profile')}><span>03</span> Profile</button>
        <p className="nav-note">Your campus community.</p>
      </nav>
      <main id="main">
        <AuthPanel service={page === 'profile' ? undefined : page === 'registration' ? 'Registration' : 'Attendance'} />
        {page === 'registration' ? <RegistrationPage /> : page === 'attendance' ? <AttendancePage /> : <ProfilePage />}
      </main>
    </div>
    <footer>Built for campus connections.<span>Registration and attendance development preview</span></footer>
  </div>;
}
