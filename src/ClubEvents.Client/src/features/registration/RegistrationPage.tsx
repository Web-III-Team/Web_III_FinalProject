import { useState, type FormEvent } from 'react';
import ServiceStatus from '../../components/ServiceStatus';
import { useAuth } from '../../auth/AuthProvider';
import { serviceUrl } from '../../config';

type Settings = { eventId: string; capacity: number; opensAt: string; closesAt: string; remainingCapacity: number };
type Registration = { id: string; eventId: string; status: string };
const api = serviceUrl('VITE_REGISTRATION_API_URL', 5104);

export default function RegistrationPage() {
  const { session } = useAuth();
  const [eventId, setEventId] = useState('');
  const [capacity, setCapacity] = useState(30);
  const [opensAt, setOpensAt] = useState('');
  const [closesAt, setClosesAt] = useState('');
  const [settings, setSettings] = useState<Settings | null>(null);
  const [message, setMessage] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [signupEventId, setSignupEventId] = useState('');
  const [registrationId, setRegistrationId] = useState('');
  const [registration, setRegistration] = useState<Registration | null>(null);
  const [signupMessage, setSignupMessage] = useState<string | null>(null);
  async function submitRegistration(event: FormEvent<HTMLFormElement>, cancel: boolean) {
    event.preventDefault();
    if (!session) return;
    setBusy(true); setSignupMessage(null);
    try {
      const target = new URL(cancel ? `/registrations/${encodeURIComponent(registrationId)}/cancel` : '/registrations', api);
      if (target.protocol !== 'https:' && !(target.protocol === 'http:' && target.hostname === 'localhost'))
        throw new Error('The service needs a secure connection.');
      const response = await fetch(target, {
        method: 'POST', credentials: 'omit', redirect: 'error',
        headers: { 'Content-Type': 'application/json', Authorization: 'Bearer ' + session.access_token },
        ...(!cancel && { body: JSON.stringify({ eventId: signupEventId }) }),
      });
      const body = await response.json();
      if (!response.ok) throw new Error(typeof body.title === 'string' ? body.title : 'Registration request failed.');
      setRegistration(body as Registration);
      setRegistrationId(body.id);
    } catch (failure) {
      setSignupMessage(failure instanceof Error ? failure.message : 'Registration request failed.');
    } finally { setBusy(false); }
  }
  async function configure(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!session) return;
    setBusy(true); setMessage(null); setSettings(null);
    try {
      const target = new URL('/registration-events', api);
      if (target.protocol !== 'https:' && !(target.protocol === 'http:' && target.hostname === 'localhost'))
        throw new Error('The service needs a secure connection.');
      const response = await fetch(target, {
        method: 'POST', credentials: 'omit', redirect: 'error',
        headers: { 'Content-Type': 'application/json', Authorization: 'Bearer ' + session.access_token },
        body: JSON.stringify({ eventId, capacity, opensAt: new Date(opensAt).toISOString(),
          closesAt: new Date(closesAt).toISOString() }),
      });
      const body = await response.json();
      if (!response.ok) throw new Error(typeof body.title === 'string' ? body.title : 'Could not configure registration.');
      setSettings(body as Settings);
    } catch (failure) {
      setMessage(failure instanceof Error ? failure.message : 'Could not configure registration.');
    } finally { setBusy(false); }
  }
  return <>
    <p className="eyebrow">Before the event</p>
    <h1>A place for every<br />new experience.</h1>
    <p className="intro">Configure registration for a published event.</p>
    <ServiceStatus service="Registration" />
    <section className="status-card">
      <h2>Registration setup</h2>
      <p className="muted">Organizers and staff can set the capacity and signup window.</p>
      <form className="feature-form" onSubmit={event => void configure(event)}>
        <label>Event ID<input value={eventId} onChange={event => setEventId(event.target.value)}
          required placeholder="Published event UUID" /></label>
        <label>Capacity<input type="number" min="1" value={capacity}
          onChange={event => setCapacity(Number(event.target.value))} required /></label>
        <label>Opens at<input type="datetime-local" value={opensAt}
          onChange={event => setOpensAt(event.target.value)} required /></label>
        <label>Closes at<input type="datetime-local" value={closesAt}
          onChange={event => setClosesAt(event.target.value)} required /></label>
        <button className="secondary" disabled={!session || busy}>Save registration settings</button>
      </form>
      {!session && <p className="muted">Sign in with an organizer or staff account to save settings.</p>}
      {message && <p role="alert" className="auth-error">{message}</p>}
      {settings && <p role="status">Registration is open for event {settings.eventId};
        {settings.remainingCapacity} places are available.</p>}
    </section>
    <section className="status-card">
      <h2>Sign up for an event</h2>
      <form className="feature-form" onSubmit={event => void submitRegistration(event, false)}>
        <label>Event ID<input value={signupEventId} onChange={event => setSignupEventId(event.target.value)}
          required placeholder="Event UUID" /></label>
        <button className="secondary" disabled={!session || busy}>Register</button>
      </form>
      <h2>Cancel a registration</h2>
      <form className="feature-form" onSubmit={event => void submitRegistration(event, true)}>
        <label>Registration ID<input value={registrationId} onChange={event => setRegistrationId(event.target.value)}
          required placeholder="Your registration UUID" /></label>
        <button className="secondary" disabled={!session || busy}>Cancel registration</button>
      </form>
      {!session && <p className="muted">Sign in to register or cancel.</p>}
      {signupMessage && <p role="alert" className="auth-error">{signupMessage}</p>}
      {registration && <p role="status">Registration {registration.id}: {registration.status}.</p>}
    </section>
  </>;
}
