import { useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { cancelBooking, getBooking, listRooms, type Booking, type Room } from '../api/venuesApi';
import type { Role } from '../auth/AuthContext';
import { Loading } from '../components/Shell';

function when(iso: string) {
  return new Date(iso).toLocaleString('en-CA', { dateStyle: 'medium', timeStyle: 'short' });
}

export function BookingDetailPage({ role }: { role: Role }) {
  const { id } = useParams<{ id: string }>();
  const [booking, setBooking] = useState<Booking | null>(null);
  const [room, setRoom] = useState<Room | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [confirming, setConfirming] = useState(false);
  const [cancelling, setCancelling] = useState(false);
  const [cancelled, setCancelled] = useState(false);
  const canCancel = role === 'organizer' || role === 'staff';

  useEffect(() => {
    if (!id) return;
    getBooking(id)
      .then(async b => {
        setBooking(b);
        // The room name is a nice-to-have; the booking still shows if the room list can't load.
        const rooms = await listRooms().catch(() => [] as Room[]);
        setRoom(rooms.find(r => r.id === b.roomId) ?? null);
      })
      .catch((e: Error) => setError(e.message));
  }, [id]);

  async function handleCancel() {
    if (!booking) return;
    setCancelling(true);
    setError(null);
    try {
      await cancelBooking(booking.id);
      setBooking(b => (b ? { ...b, status: 'Cancelled' } : b));
      setCancelled(true);
      setConfirming(false);
    } catch (err: unknown) {
      setError(err instanceof Error ? err.message : 'Cancellation failed.');
    } finally {
      setCancelling(false);
    }
  }

  const isCancelled = booking?.status === 'Cancelled';

  return <div className="workspace-grid">
    <section className="panel">
      <div className="panel-header">
        <div><h2>Booking</h2><p>Reservation details.</p></div>
        <Link to="/rooms" className="button ghost">Back to rooms</Link>
      </div>

      {error && <p className="notice error" role="alert">{error}</p>}
      {cancelled && <p className="notice success" role="status">This booking has been cancelled.</p>}

      {!booking ? (!error && <Loading label="Loading booking…" />) : <div className="record-card">
        <span className={`badge ${isCancelled ? 'cancelled' : 'active'}`}>{booking.status}</span>
        <h3>{room ? `${room.name} · ${room.building}` : 'Room booking'}</h3>
        <p className="record-id">{booking.id}</p>
        <dl className="detail-list">
          <div><dt>Starts</dt><dd>{when(booking.startsAt)}</dd></div>
          <div><dt>Ends</dt><dd>{when(booking.endsAt)}</dd></div>
          <div><dt>Expected attendees</dt><dd>{booking.expectedAttendees}{room ? ` of ${room.capacity}` : ''}</dd></div>
          {!room && <div><dt>Room</dt><dd className="record-id">{booking.roomId}</dd></div>}
          <div><dt>Event</dt><dd className="record-id">{booking.eventId}</dd></div>
          <div><dt>Booked</dt><dd>{when(booking.createdAt)}</dd></div>
        </dl>
      </div>}
    </section>

    {booking && !isCancelled && canCancel && <section className="panel">
      <div className="panel-header"><div><h2>Cancel this booking</h2><p>The room becomes available to others right away.</p></div></div>
      {!confirming
        ? <button className="button danger" onClick={() => setConfirming(true)}>Cancel booking</button>
        : <>
          <p className="notice error">Are you sure? This can’t be undone.</p>
          <div className="form-actions">
            <button className="button danger" onClick={() => void handleCancel()} disabled={cancelling}>{cancelling ? 'Cancelling…' : 'Yes, cancel booking'}</button>
            <button className="button ghost" onClick={() => setConfirming(false)} disabled={cancelling}>Keep booking</button>
          </div>
        </>}
    </section>}
  </div>;
}
