import { useEffect, useState } from 'react';
import { useParams, Link } from 'react-router-dom';
import { getBooking, cancelBooking, type Booking } from '../api/venuesApi';

function statusBadge(status: string) {
  const cls =
    status === 'Confirmed' ? 'badge badge-confirmed' :
    status === 'Cancelled' ? 'badge badge-cancelled' :
    'badge badge-pending';
  return <span className={cls}>{status}</span>;
}

function fmt(iso: string) {
  return new Date(iso).toLocaleString('en-CA', {
    dateStyle: 'medium', timeStyle: 'short',
  });
}

export function BookingDetailPage() {
  const { id } = useParams<{ id: string }>();
  const [booking, setBooking]   = useState<Booking | null>(null);
  const [error, setError]       = useState<string | null>(null);
  const [cancelling, setCancelling] = useState(false);
  const [cancelled, setCancelled]   = useState(false);

  useEffect(() => {
    if (id) getBooking(id).then(setBooking).catch(e => setError(e.message));
  }, [id]);

  async function handleCancel() {
    if (!booking || !confirm('Cancel this booking? This cannot be undone.')) return;
    setCancelling(true);
    setError(null);
    try {
      await cancelBooking(booking.id);
      setBooking(b => b ? { ...b, status: 'Cancelled' } : b);
      setCancelled(true);
    } catch (err: unknown) {
      setError(err instanceof Error ? err.message : 'Cancellation failed.');
    } finally {
      setCancelling(false);
    }
  }

  return (
    <>
      <div className="page-header">
        <div>
          <div className="page-title">Booking detail</div>
          <div className="page-subtitle">{id}</div>
        </div>
        <Link to="/rooms" className="btn btn-ghost">Back to rooms</Link>
      </div>

      {error && <div className="alert alert-error">{error}</div>}
      {cancelled && <div className="alert alert-warn">Booking has been cancelled.</div>}

      {!booking ? (
        error ? null : <div className="loading"><div className="spinner" />Loading booking…</div>
      ) : (
        <div className="detail-panel">
          <div className="detail-panel-header">
            <span style={{ fontWeight: 600, fontSize: '0.9rem' }}>Booking</span>
            {statusBadge(booking.status)}
          </div>

          <div className="detail-row">
            <span className="detail-key">Booking ID</span>
            <span className="detail-val" style={{ fontFamily: 'monospace', fontSize: '0.8rem' }}>{booking.id}</span>
          </div>
          <div className="detail-row">
            <span className="detail-key">Room ID</span>
            <span className="detail-val" style={{ fontFamily: 'monospace', fontSize: '0.8rem' }}>{booking.roomId}</span>
          </div>
          <div className="detail-row">
            <span className="detail-key">Event ID</span>
            <span className="detail-val" style={{ fontFamily: 'monospace', fontSize: '0.8rem' }}>{booking.eventId}</span>
          </div>
          <div className="detail-row">
            <span className="detail-key">Start</span>
            <span className="detail-val">{fmt(booking.startsAt)}</span>
          </div>
          <div className="detail-row">
            <span className="detail-key">End</span>
            <span className="detail-val">{fmt(booking.endsAt)}</span>
          </div>
          <div className="detail-row">
            <span className="detail-key">Attendees</span>
            <span className="detail-val">{booking.expectedAttendees}</span>
          </div>
          <div className="detail-row">
            <span className="detail-key">Created</span>
            <span className="detail-val">{fmt(booking.createdAt)}</span>
          </div>

          {booking.status !== 'Cancelled' && (
            <div style={{ padding: '1rem 1.25rem' }}>
              <button
                className="btn btn-danger"
                onClick={handleCancel}
                disabled={cancelling}
              >
                {cancelling ? 'Cancelling…' : 'Cancel booking'}
              </button>
            </div>
          )}
        </div>
      )}
    </>
  );
}
