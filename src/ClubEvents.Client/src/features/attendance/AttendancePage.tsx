import { useState, type FormEvent } from 'react';
import ServiceStatus from '../../components/ServiceStatus';
import { useAuth } from '../../auth/AuthProvider';
import { serviceUrl } from '../../config';

type Session = { eventId: string; status: string };
type CheckIn = { id: string; registrationId: string; checkedInAt: string };
const api = serviceUrl('VITE_ATTENDANCE_API_URL', 5105);

export default function AttendancePage() {
  const { session } = useAuth();
  const [eventId, setEventId] = useState('');
  const [current, setCurrent] = useState<Session | null>(null);
  const [message, setMessage] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [registrationId, setRegistrationId] = useState('');
  const [checkIn, setCheckIn] = useState<CheckIn | null>(null);
  async function checkInAttendee(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!session) return;
    setBusy(true); setMessage(null); setCheckIn(null);
    try {
      const target = new URL(`/check-in-sessions/${encodeURIComponent(eventId)}/check-ins`, api);
      if (target.protocol !== 'https:' && !(target.protocol === 'http:' && target.hostname === 'localhost'))
        throw new Error('The service needs a secure connection.');
      const response = await fetch(target, {
        method: 'POST', credentials: 'omit', redirect: 'error',
        headers: { 'Content-Type': 'application/json', Authorization: 'Bearer ' + session.access_token },
        body: JSON.stringify({ registrationId }),
      });
      const body = await response.json();
      if (!response.ok) throw new Error(typeof body.title === 'string' ? body.title : 'Could not check in attendee.');
      setCheckIn(body as CheckIn);
    } catch (failure) {
      setMessage(failure instanceof Error ? failure.message : 'Could not check in attendee.');
    } finally { setBusy(false); }
  }
  async function update(event: FormEvent<HTMLFormElement>, close: boolean) {
    event.preventDefault();
    if (!session) return;
    setBusy(true); setMessage(null);
    try {
      const target = new URL(close ? `/check-in-sessions/${encodeURIComponent(eventId)}/close` : '/check-in-sessions', api);
      if (target.protocol !== 'https:' && !(target.protocol === 'http:' && target.hostname === 'localhost'))
        throw new Error('The service needs a secure connection.');
      const response = await fetch(target, {
        method: 'POST', credentials: 'omit', redirect: 'error',
        headers: { 'Content-Type': 'application/json', Authorization: 'Bearer ' + session.access_token },
        ...(!close && { body: JSON.stringify({ eventId }) }),
      });
      const body = await response.json();
      if (!response.ok) throw new Error(typeof body.title === 'string' ? body.title : 'Could not update the session.');
      setCurrent(body as Session);
    } catch (failure) {
      setMessage(failure instanceof Error ? failure.message : 'Could not update the session.');
    } finally { setBusy(false); }
  }
  return <>
    <p className="eyebrow">On the day</p>
    <h1>Welcome everyone.<br />Make it count.</h1>
    <p className="intro">Open and close check-in sessions for published events.</p>
    <ServiceStatus service="Attendance" />
    <section className="status-card">
      <h2>Check-in session</h2>
      <form className="feature-form" onSubmit={event => void update(event, false)}>
        <label>Event ID<input value={eventId} onChange={event => setEventId(event.target.value)}
          required placeholder="Published event UUID" /></label>
        <button className="secondary" disabled={!session || busy}>Open session</button>
      </form>
      <form className="feature-form" onSubmit={event => void update(event, true)}>
        <button className="secondary" disabled={!session || busy || !eventId}>Close session</button>
      </form>
      <h2>Check in an attendee</h2>
      <form className="feature-form" onSubmit={event => void checkInAttendee(event)}>
        <label>Registration ID<input value={registrationId} onChange={event => setRegistrationId(event.target.value)}
          required placeholder="Active registration UUID" /></label>
        <button className="secondary" disabled={!session || busy || !eventId}>Check in</button>
      </form>
      {!session && <p className="muted">Sign in with a staff or organizer account to manage sessions.</p>}
      {message && <p role="alert" className="auth-error">{message}</p>}
      {current && <p role="status">Session for {current.eventId} is {current.status}.</p>}
      {checkIn && <p role="status">Check-in {checkIn.id} recorded.</p>}
    </section>
  </>;
}
