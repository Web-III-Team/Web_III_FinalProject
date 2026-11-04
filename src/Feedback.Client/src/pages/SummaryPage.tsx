import { useState } from 'react';
import { getEventSummary, type FeedbackSummary } from '../api/feedbackApi';

export function SummaryPage() {
  const [eventId, setEventId] = useState('');
  const [summary, setSummary] = useState<FeedbackSummary | null>(null);
  const [error, setError]     = useState<string | null>(null);
  const [loading, setLoading] = useState(false);

  async function handleLookup(e: React.FormEvent) {
    e.preventDefault();
    setError(null);
    setSummary(null);
    setLoading(true);
    try {
      setSummary(await getEventSummary(eventId));
    } catch (err: unknown) {
      setError(err instanceof Error ? err.message : 'Unknown error');
    } finally {
      setLoading(false);
    }
  }

  return (
    <div>
      <h2>Feedback Summary</h2>
      <form onSubmit={handleLookup} style={{ display: 'flex', gap: '0.5rem', alignItems: 'flex-end' }}>
        <label>
          Event ID
          <input value={eventId} onChange={e => setEventId(e.target.value)}
            required pattern="[0-9a-fA-F-]{36}" placeholder="UUID"
            style={{ display: 'block', marginTop: '0.25rem', padding: '0.4rem', width: 300 }} />
        </label>
        <button type="submit" disabled={loading}>Look Up</button>
      </form>

      {loading && <p>Loading…</p>}
      {error   && <p style={{ color: 'red' }}>{error}</p>}
      {summary && (
        <div style={{ marginTop: '1.5rem' }}>
          <p><strong>Responses:</strong> {summary.responseCount}</p>
          <p><strong>Average rating:</strong> {summary.averageRating?.toFixed(2) ?? 'N/A'}</p>
          <table style={{ borderCollapse: 'collapse', marginTop: '0.5rem' }}>
            <thead>
              <tr>
                {['1','2','3','4','5'].map(r => <th key={r} style={th}>★ {r}</th>)}
              </tr>
            </thead>
            <tbody>
              <tr>
                {['1','2','3','4','5'].map(r => <td key={r} style={td}>{summary.ratingCounts[r] ?? 0}</td>)}
              </tr>
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
}

const th: React.CSSProperties = { padding: '0.5rem 1rem', borderBottom: '1px solid #ccc' };
const td: React.CSSProperties = { padding: '0.5rem 1rem', textAlign: 'center' };
