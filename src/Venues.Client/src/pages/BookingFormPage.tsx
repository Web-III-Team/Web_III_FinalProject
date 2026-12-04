import { useEffect, useState, type ChangeEvent, type FormEvent } from 'react';
import { Link, useNavigate, useSearchParams } from 'react-router-dom';
import { createBooking, listRooms, type Room } from '../api/venuesApi';
import type { Role } from '../auth/AuthContext';

export function BookingFormPage({ role }: { role: Role }) {
  const navigate = useNavigate();
  const [searchParams] = useSearchParams();
  const canBook = role === 'organizer' || role === 'staff';

  const [rooms, setRooms] = useState<Room[]>([]);
  const [form, setForm] = useState({
    roomId: searchParams.get('roomId') ?? '',
    eventId: '',
    startsAt: '',
    endsAt: '',
    expectedAttendees: 1,
  });
  const [error, setError] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);

  useEffect(() => {
    listRooms().then(setRooms).catch((e: Error) => setError(e.message));
  }, []);

  const selected = rooms.find(r => r.id === form.roomId);

  const setField = (field: keyof typeof form) =>
    (e: ChangeEvent<HTMLInputElement | HTMLSelectElement>) =>
      setForm(f => ({ ...f, [field]: field === 'expectedAttendees' ? Number(e.target.value) : e.target.value }));

  async function handleSubmit(e: FormEvent) {
    e.preventDefault();
    setError(null);
    if (form.startsAt && form.endsAt && new Date(form.endsAt) <= new Date(form.startsAt)) {
      setError('The end time must be after the start time.');
      return;
    }
    setSubmitting(true);
    try {
      const booking = await createBooking({
        ...form,
        startsAt: new Date(form.startsAt).toISOString(),
        endsAt: new Date(form.endsAt).toISOString(),
      });
      navigate(`/bookings/${booking.id}`);
    } catch (err: unknown) {
      setError(err instanceof Error ? err.message : 'Booking failed. Please try again.');
    } finally {
      setSubmitting(false);
    }
  }

  return <div className="workspace-grid">
    <section className="panel">
      <div className="panel-header"><div><h2>Booking details</h2><p>All fields are required.</p></div></div>

      {!canBook && <p className="notice info">Only organizers and staff can book rooms. You can still browse what’s available.</p>}
      {error && <p className="notice error" role="alert">{error}</p>}

      <form onSubmit={handleSubmit} className="stack">
        <label className="field">Room
          <select value={form.roomId} onChange={setField('roomId')} required disabled={!canBook}>
            <option value="">Select a room…</option>
            {rooms.map(r => <option key={r.id} value={r.id}>{r.name} · {r.building} ({r.capacity} seats)</option>)}
          </select>
        </label>

        <label className="field">Event ID
          <input value={form.eventId} onChange={setField('eventId')} required disabled={!canBook}
            pattern="[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}"
            placeholder="xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx" />
          <small>Find this on the event’s page in Club Events.</small>
        </label>

        <div className="field-grid">
          <label className="field">Starts
            <input type="datetime-local" value={form.startsAt} onChange={setField('startsAt')} required disabled={!canBook} />
          </label>
          <label className="field">Ends
            <input type="datetime-local" value={form.endsAt} onChange={setField('endsAt')} required disabled={!canBook} />
          </label>
        </div>

        <label className="field">Expected attendees
          <input type="number" min={1} max={selected?.capacity} value={form.expectedAttendees} onChange={setField('expectedAttendees')} required disabled={!canBook} />
          {selected && <small>{selected.name} fits up to {selected.capacity} people.</small>}
        </label>

        <div className="form-actions">
          <button type="submit" className="button primary" disabled={!canBook || submitting}>{submitting ? 'Booking…' : 'Confirm booking'}</button>
          <Link to="/rooms" className="button ghost">Cancel</Link>
        </div>
      </form>
    </section>

    <section className="panel">
      <div className="panel-header"><div><h2>Before you book</h2><p>A few things to keep in mind.</p></div></div>
      <ul className="tips">
        <li><b>01</b><span>Bookings can’t overlap. If someone already has the room at that time, you’ll be asked to pick another slot.</span></li>
        <li><b>02</b><span>Expected attendees can’t be more than the room’s capacity.</span></li>
        <li><b>03</b><span>Booking a room doesn’t change the event itself. Keep the event’s time in sync yourself.</span></li>
      </ul>
    </section>
  </div>;
}
