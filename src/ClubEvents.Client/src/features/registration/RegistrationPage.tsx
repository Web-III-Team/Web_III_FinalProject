import { useState, type FormEvent } from 'react';
import ServiceStatus from '../../components/ServiceStatus';
import { useAuth } from '../../auth/AuthProvider';

type Settings = { eventId: string; capacity: number; opensAt: string; closesAt: string; remainingCapacity: number };
const api = import.meta.env.VITE_REGISTRATION_API_URL || 'http://localhost:5104';

export default function RegistrationPage() {
  const { session } = useAuth();
  const [eventId, setEventId] = useState('');
  const [capacity, setCapacity] = useState(30);
  const [opensAt, setOpensAt] = useState('');
  const [closesAt, setClosesAt] = useState('');
  const [settings, setSettings] = useState<Settings | null>(null);
  const [message, setMessage] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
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
  </>;
}
