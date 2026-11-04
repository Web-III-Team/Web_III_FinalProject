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

  if (loading) return <p>Loading rooms…</p>;
  if (error)   return <p style={{ color: 'red' }}>Error: {error}</p>;

  return (
    <div>
      <h2>Available Rooms</h2>
      <Link to="/book">Book a Room</Link>
      {rooms.length === 0 ? (
        <p>No rooms found.</p>
      ) : (
        <table style={{ width: '100%', borderCollapse: 'collapse', marginTop: '1rem' }}>
          <thead>
            <tr>
              <th style={th}>Name</th>
              <th style={th}>Building</th>
              <th style={th}>Capacity</th>
            </tr>
          </thead>
          <tbody>
            {rooms.map(r => (
              <tr key={r.id}>
                <td style={td}>{r.name}</td>
                <td style={td}>{r.building}</td>
                <td style={td}>{r.capacity}</td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </div>
  );
}

const th: React.CSSProperties = { textAlign: 'left', borderBottom: '1px solid #ccc', padding: '0.5rem' };
const td: React.CSSProperties = { padding: '0.5rem', borderBottom: '1px solid #eee' };
