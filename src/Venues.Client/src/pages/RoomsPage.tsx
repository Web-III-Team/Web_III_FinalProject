import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { listRooms, type Room } from '../api/venuesApi';
import { Loading } from '../components/Shell';

export function RoomsPage() {
  const [rooms, setRooms] = useState<Room[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    listRooms()
      .then(setRooms)
      .catch((e: Error) => setError(e.message))
      .finally(() => setLoading(false));
  }, []);

  return <section className="panel">
    <div className="panel-header">
      <div><h2>Rooms</h2><p>Every bookable space, with its building and capacity.</p></div>
      <Link to="/book" className="button primary">Book a room</Link>
    </div>

    {error && <p className="notice error" role="alert">{error}</p>}

    {loading ? <Loading label="Loading rooms…" />
      : !error && rooms.length === 0 ? <div className="empty-state"><h2>No rooms yet</h2><p>No rooms have been set up. Check back soon.</p></div>
      : rooms.length > 0 && <div className="table-wrap">
        <table className="data-table">
          <thead><tr><th>Room</th><th className="hide-sm">Building</th><th>Capacity</th><th className="actions"><span className="sr-only">Book</span></th></tr></thead>
          <tbody>
            {rooms.map(room => <tr key={room.id}>
              <td><strong>{room.name}</strong></td>
              <td className="hide-sm">{room.building}</td>
              <td>{room.capacity} seats</td>
              <td className="actions"><Link to={`/book?roomId=${room.id}`} className="button secondary" aria-label={`Book ${room.name}`}>Book</Link></td>
            </tr>)}
          </tbody>
        </table>
      </div>}
  </section>;
}
