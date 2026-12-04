import { BrowserRouter, Navigate, Route, Routes, useLocation } from 'react-router-dom';
import { useAuth } from './auth/AuthContext';
import { Shell, type NavEntry, type PageHeading } from './components/Shell';
import { WelcomePanel, type WelcomeCopy } from './components/WelcomePanel';
import { SubmitFeedbackPage } from './pages/SubmitFeedbackPage';
import { SummaryPage } from './pages/SummaryPage';

const NAV: NavEntry[] = [
  { to: '/submit', label: 'Feedback', icon: '★' },
  { to: '/summary', label: 'Summary', icon: '◔' },
];

const WELCOME: WelcomeCopy = {
  eyebrow: 'EVENTS. VOICES. IDEAS.',
  headline: ['Every event gets', 'better with you.'],
  body: 'Tell organizers what worked and what didn’t, so the next event is even better.',
  steps: ['Attend an event', 'Rate it', 'Shape the next one'],
  signInPrompt: 'Sign in with your Club Events account to leave feedback for events you attended.',
};

const HEADINGS: Record<string, { crumb: string; heading: PageHeading }> = {
  '/submit': { crumb: 'Feedback', heading: { eyebrow: 'YOUR VOICE MATTERS', title: 'How was the event?', description: 'Rate an event you attended and leave a comment for the organizers.' } },
  '/summary': { crumb: 'Summary', heading: { eyebrow: 'OPEN TO EVERYONE', title: 'See how an event went.', description: 'Look up any event to see its average rating and how responses break down. No sign-in needed.' } },
};

function Workspace() {
  const { status, account } = useAuth();
  const { pathname } = useLocation();
  const signedIn = status === 'signed-in' && !!account;
  const page = HEADINGS[pathname] ?? HEADINGS['/submit'];

  // The summary is public, so it works signed in or out.
  if (pathname === '/summary')
    return <Shell service="Event Feedback" nav={NAV} crumb={page.crumb} heading={page.heading}><SummaryPage /></Shell>;

  if (!signedIn) {
    return <Shell service="Event Feedback" nav={NAV} crumb="Welcome" heading={{ eyebrow: 'YOUR VOICE MATTERS', title: 'Help make the next one better.', description: 'Sign in to rate events you attended. Anyone can view an event’s summary.' }}>
      <WelcomePanel copy={WELCOME} />
      <div className="workspace-grid introduction-grid">
        <section className="intro-card"><span className="intro-number">01 / FEEDBACK</span><h3>Quick and honest.</h3><p>Give a rating from one to five and add a comment if you like. One response per event you attended.</p></section>
        <section className="intro-card"><span className="intro-number">02 / SUMMARIES</span><h3>Open to everyone.</h3><p>Anyone can see how an event was rated, without signing in.</p></section>
      </div>
    </Shell>;
  }

  return <Shell service="Event Feedback" nav={NAV} crumb={page.crumb} heading={page.heading}>
    {!account!.role
      ? <section className="panel empty-state"><h2>Your account needs access</h2><p>Your account is ready, but it doesn’t have a role yet. Contact your team administrator to start leaving feedback.</p></section>
      : <Routes>
          <Route path="/submit" element={<SubmitFeedbackPage />} />
          <Route path="*" element={<Navigate to="/submit" replace />} />
        </Routes>}
  </Shell>;
}

export default function App() {
  return <BrowserRouter><Workspace /></BrowserRouter>;
}
