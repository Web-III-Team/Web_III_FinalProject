import { useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { listRooms, createBooking, type Room } from '../api/venuesApi';

export function BookingFormPage() {
  const navigate = useNavigate();
  const [rooms, setRooms] = useState<Room[]>([]);
  const [form, setForm] = useState({
    roomId: '', eventId: '', startsAt: '', endsAt: '', expectedAttendees: 1,
  });
  const [error, setError] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);

  useEffect(() => { listRooms().then(setRooms).catch(e => setError(e.message)); }, []);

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
      setError(err instanceof Error ? err.message : 'Unknown error');
    } finally {
      setSubmitting(false);
    }
  }

  const set = (field: string) => (e: React.ChangeEvent<HTMLInputElement | HTMLSelectElement>) =>
    setForm(f => ({ ...f, [field]: field === 'expectedAttendees' ? Number(e.target.value) : e.target.value }));

  return (
    <div>
      <h2>Book a Room</h2>
      {error && <p style={{ color: 'red' }}>{error}</p>}
      <form onSubmit={handleSubmit} style={{ display: 'grid', gap: '0.75rem', maxWidth: 420 }}>
        <label>
          Room
          <select value={form.roomId} onChange={set('roomId')} required style={input}>
            <option value="">— select a room —</option>
            {rooms.map(r => <option key={r.id} value={r.id}>{r.name} ({r.building}, cap. {r.capacity})</option>)}
          </select>
        </label>
        <label>
          Event ID (UUID)
          <input value={form.eventId} onChange={set('eventId')} required pattern="[0-9a-fA-F-]{36}" style={input} />
        </label>
        <label>
          Start
          <input type="datetime-local" value={form.startsAt} onChange={set('startsAt')} required style={input} />
        </label>
        <label>
          End
          <input type="datetime-local" value={form.endsAt} onChange={set('endsAt')} required style={input} />
        </label>
        <label>
          Expected Attendees
          <input type="number" min={1} value={form.expectedAttendees} onChange={set('expectedAttendees')} required style={input} />
        </label>
        <button type="submit" disabled={submitting}>{submitting ? 'Booking…' : 'Book Room'}</button>
      </form>
    </div>
  );
}

const input: React.CSSProperties = { display: 'block', width: '100%', marginTop: '0.25rem', padding: '0.4rem' };
