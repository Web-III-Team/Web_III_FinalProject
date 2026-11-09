import { useEffect, useState } from 'react';
import { useNavigate, useSearchParams, Link } from 'react-router-dom';
import { listRooms, createBooking, type Room } from '../api/venuesApi';

export function BookingFormPage() {
  const navigate = useNavigate();
  const [searchParams] = useSearchParams();
  const preselectedRoom = searchParams.get('roomId') ?? '';

  const [rooms, setRooms] = useState<Room[]>([]);
  const [form, setForm] = useState({
    roomId: preselectedRoom,
    eventId: '',
    startsAt: '',
    endsAt: '',
    expectedAttendees: 1,
  });
  const [error, setError] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);

  useEffect(() => {
    listRooms().then(setRooms).catch(e => setError(e.message));
  }, []);

  const setField = (field: string) =>
    (e: React.ChangeEvent<HTMLInputElement | HTMLSelectElement>) =>
      setForm(f => ({ ...f, [field]: field === 'expectedAttendees' ? Number(e.target.value) : e.target.value }));

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault();
    setError(null);
    setSubmitting(true);
    try {
      const booking = await createBooking({
        ...form,
        startsAt: new Date(form.startsAt).toISOString(),
        endsAt:   new Date(form.endsAt).toISOString(),
      });
      navigate(`/bookings/${booking.id}`);
    } catch (err: unknown) {
      setError(err instanceof Error ? err.message : 'Booking failed — please try again.');
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <>
      <div className="page-header">
        <div>
          <div className="page-title">New booking</div>
          <div className="page-subtitle">Reserve a room for your event. Requires organizer role.</div>
        </div>
        <Link to="/rooms" className="btn btn-ghost">Back to rooms</Link>
      </div>

      {error && <div className="alert alert-error">{error}</div>}

      <form onSubmit={handleSubmit} className="form-stack">
        <div className="field">
          <label htmlFor="room">Room</label>
          <select id="room" value={form.roomId} onChange={setField('roomId')} required>
            <option value="">Select a room…</option>
            {rooms.map(r => (
              <option key={r.id} value={r.id}>
                {r.name} — {r.building} (cap. {r.capacity})
              </option>
            ))}
          </select>
        </div>

        <div className="field">
          <label htmlFor="eventId">Event ID</label>
          <input
            id="eventId"
            value={form.eventId}
            onChange={setField('eventId')}
            required
            pattern="[0-9a-fA-F\-]{36}"
            placeholder="xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx"
          />
          <span className="hint">The UUID of the event from the Club Events system.</span>
        </div>

        <div className="form-row">
          <div className="field">
            <label htmlFor="startsAt">Start time</label>
            <input
              id="startsAt"
              type="datetime-local"
              value={form.startsAt}
              onChange={setField('startsAt')}
              required
            />
          </div>
          <div className="field">
            <label htmlFor="endsAt">End time</label>
            <input
              id="endsAt"
              type="datetime-local"
              value={form.endsAt}
              onChange={setField('endsAt')}
              required
            />
          </div>
        </div>

        <div className="field" style={{ maxWidth: 160 }}>
          <label htmlFor="attendees">Expected attendees</label>
          <input
            id="attendees"
            type="number"
            min={1}
            value={form.expectedAttendees}
            onChange={setField('expectedAttendees')}
            required
          />
        </div>

        <div style={{ display: 'flex', gap: '0.75rem', paddingTop: '0.25rem' }}>
          <button type="submit" className="btn btn-primary" disabled={submitting}>
            {submitting ? 'Booking…' : 'Confirm booking'}
          </button>
          <Link to="/rooms" className="btn btn-ghost">Cancel</Link>
        </div>
      </form>
    </>
  );
}
