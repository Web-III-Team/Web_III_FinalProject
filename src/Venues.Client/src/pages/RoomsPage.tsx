import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { listRooms, type Room } from '../api/venuesApi';

export function RoomsPage() {
  const [rooms, setRooms] = useState<Room[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    listRooms()
      .then(setRooms)
      .catch(e => setError(e.message))
      .finally(() => setLoading(false));
  }, []);

  return (
    <>
      <div className="page-header">
        <div>
          <div className="page-title">Available rooms</div>
          <div className="page-subtitle">Select a room to book it for your event.</div>
        </div>
        <Link to="/book" className="btn btn-primary">Book a room</Link>
      </div>

      {error && <div className="alert alert-error">{error}</div>}

      {loading ? (
        <div className="loading"><div className="spinner" />Loading rooms…</div>
      ) : rooms.length === 0 ? (
        <div className="empty">No rooms are configured yet.</div>
      ) : (
        <table className="data-table">
          <thead>
            <tr>
              <th>Room name</th>
              <th>Building</th>
              <th>Capacity</th>
              <th></th>
            </tr>
          </thead>
          <tbody>
            {rooms.map(r => (
              <tr key={r.id}>
                <td style={{ fontWeight: 500 }}>{r.name}</td>
                <td>{r.building}</td>
                <td>{r.capacity} seats</td>
                <td style={{ textAlign: 'right' }}>
                  <Link
                    to={`/book?roomId=${r.id}`}
                    className="btn btn-ghost"
                    style={{ padding: '0.3rem 0.75rem', fontSize: '0.8rem' }}
                  >
                    Book
                  </Link>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </>
  );
}
