import { useState } from 'react';
import { getEventSummary, type FeedbackSummary } from '../api/feedbackApi';

function RatingBar({ label, count, total }: { label: string; count: number; total: number }) {
  const pct = total > 0 ? (count / total) * 100 : 0;
  return (
    <div className="rating-bar-row">
      <span className="rating-bar-label">★ {label}</span>
      <div className="bar-track">
        <div className="bar-fill" style={{ width: `${pct}%` }} />
      </div>
      <span className="rating-bar-count">{count}</span>
    </div>
  );
}

function StarDisplay({ rating }: { rating: number }) {
  return (
    <span style={{ color: 'var(--star-on)', fontSize: '0.9rem' }}>
      {[1,2,3,4,5].map(n => (
        <span key={n} style={{ color: n <= Math.round(rating) ? 'var(--star-on)' : 'var(--star-off)' }}>★</span>
      ))}
    </span>
  );
}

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
      setError(err instanceof Error ? err.message : 'Lookup failed — check the event ID.');
    } finally {
      setLoading(false);
    }
  }

  return (
    <>
      <div className="page-header">
        <div>
          <div className="page-title">Event feedback summary</div>
          <div className="page-subtitle">Public — no sign-in required.</div>
        </div>
      </div>

      <form onSubmit={handleLookup} className="lookup-row">
        <div className="field">
          <label htmlFor="eventId">Event ID</label>
          <input
            id="eventId"
            value={eventId}
            onChange={e => setEventId(e.target.value)}
            required
            pattern="[0-9a-fA-F\-]{36}"
            placeholder="xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx"
          />
        </div>
        <button type="submit" className="btn btn-primary" disabled={loading}>
          {loading ? 'Loading…' : 'Look up'}
        </button>
      </form>

      {error && <div className="alert alert-error">{error}</div>}

      {loading && <div className="loading"><div className="spinner" />Loading summary…</div>}

      {summary && (
        summary.responseCount === 0 ? (
          <div className="empty">No feedback recorded for this event yet.</div>
        ) : (
          <div className="summary-card">
            <div className="summary-header">
              <div>
                <div className="summary-avg">
                  {summary.averageRating != null ? summary.averageRating.toFixed(1) : '—'}
                </div>
                {summary.averageRating != null && (
                  <StarDisplay rating={summary.averageRating} />
                )}
              </div>
              <div className="summary-meta">
                {summary.responseCount} response{summary.responseCount !== 1 ? 's' : ''}
              </div>
            </div>
            {[5,4,3,2,1].map(n => (
              <RatingBar
                key={n}
                label={String(n)}
                count={summary.ratingCounts[String(n)] ?? 0}
                total={summary.responseCount}
              />
            ))}
          </div>
        )
      )}
    </>
  );
}
