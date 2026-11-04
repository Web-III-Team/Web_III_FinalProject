import { useEffect, useState } from 'react';
import { useParams, Link } from 'react-router-dom';
import { getBooking, cancelBooking, type Booking } from '../api/venuesApi';

export function BookingDetailPage() {
  const { id } = useParams<{ id: string }>();
  const [booking, setBooking] = useState<Booking | null>(null);
  const [error, setError]     = useState<string | null>(null);
  const [cancelling, setCancelling] = useState(false);

  useEffect(() => {
    if (id) getBooking(id).then(setBooking).catch(e => setError(e.message));
  }, [id]);

  async function handleCancel() {
    if (!booking || !confirm('Cancel this booking?')) return;
    setCancelling(true);
    try {
      await cancelBooking(booking.id);
      setBooking(b => b ? { ...b, status: 'Cancelled' } : b);
    } catch (err: unknown) {
      setError(err instanceof Error ? err.message : 'Cancel failed');
    } finally {
      setCancelling(false);
    }
  }

  if (error)   return <p style={{ color: 'red' }}>Error: {error}</p>;
  if (!booking) return <p>Loading booking…</p>;

  return (
    <div>
      <h2>Booking Detail</h2>
      <Link to="/">← Rooms</Link>
      <dl style={{ marginTop: '1rem' }}>
        <dt>ID</dt>          <dd>{booking.id}</dd>
        <dt>Room ID</dt>     <dd>{booking.roomId}</dd>
        <dt>Event ID</dt>    <dd>{booking.eventId}</dd>
        <dt>Start</dt>       <dd>{new Date(booking.startsAt).toLocaleString()}</dd>
        <dt>End</dt>         <dd>{new Date(booking.endsAt).toLocaleString()}</dd>
        <dt>Attendees</dt>   <dd>{booking.expectedAttendees}</dd>
        <dt>Status</dt>      <dd>{booking.status}</dd>
        <dt>Created</dt>     <dd>{new Date(booking.createdAt).toLocaleString()}</dd>
      </dl>
      {booking.status !== 'Cancelled' && (
        <button onClick={handleCancel} disabled={cancelling} style={{ marginTop: '1rem', color: 'red' }}>
          {cancelling ? 'Cancelling…' : 'Cancel Booking'}
        </button>
      )}
    </div>
  );
}
