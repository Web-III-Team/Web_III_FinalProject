import { useEffect, useState, type FormEvent } from 'react';
import { useSearchParams } from 'react-router-dom';
import { getEventSummary, type FeedbackSummary } from '../api/feedbackApi';
import { Loading } from '../components/Shell';

const UUID = '[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}';

function Stars({ rating }: { rating: number }) {
  const rounded = Math.round(rating);
  return <span className="stars" aria-label={`${rating.toFixed(1)} out of 5`}>
    {[1, 2, 3, 4, 5].map(n => <span key={n} className={n <= rounded ? '' : 'off'} aria-hidden="true">★</span>)}
  </span>;
}

export function SummaryPage() {
  const [params, setParams] = useSearchParams();
  const [eventId, setEventId] = useState(params.get('eventId') ?? '');
  const [summary, setSummary] = useState<FeedbackSummary | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(false);

  async function lookup(id: string) {
    setError(null);
    setSummary(null);
    setLoading(true);
    try {
      setSummary(await getEventSummary(id));
      setParams({ eventId: id }, { replace: true });
    } catch (err: unknown) {
      setError(err instanceof Error ? err.message : 'Lookup failed. Check the event ID.');
    } finally {
      setLoading(false);
    }
  }

  // Opened from "See the summary": look it up straight away.
  useEffect(() => {
    const initial = params.get('eventId');
    if (initial) void lookup(initial);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  function handleSubmit(e: FormEvent) {
    e.preventDefault();
    void lookup(eventId.trim());
  }

  return <div className="workspace-grid">
    <section className="panel">
      <div className="panel-header"><div><h2>Find an event</h2><p>Paste the event’s ID to see its ratings.</p></div></div>
      <form onSubmit={handleSubmit} className="lookup">
        <label className="field">Event ID
          <input value={eventId} onChange={e => setEventId(e.target.value)} required pattern={UUID} placeholder="xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx" />
        </label>
        <button type="submit" className="button primary" disabled={loading}>{loading ? 'Looking up…' : 'Look up'}</button>
      </form>
      {error && <p className="notice error" role="alert">{error}</p>}
      {loading && <Loading label="Loading summary…" />}
    </section>

    <section className="panel" aria-live="polite">
      {!summary ? <div className="empty-state"><h2>No event selected</h2><p>Look up an event to see its average rating and how responses break down.</p></div>
        : summary.responseCount === 0 ? <div className="empty-state"><h2>No feedback yet</h2><p>Nobody has rated this event yet. Check back after people have had a chance to respond.</p></div>
        : <>
          <p className="eyebrow">AVERAGE RATING</p>
          <div className="score">
            <strong>{summary.averageRating?.toFixed(1) ?? '–'}</strong>
            {summary.averageRating != null && <Stars rating={summary.averageRating} />}
            <span className="muted">{summary.responseCount} response{summary.responseCount === 1 ? '' : 's'}</span>
          </div>
          <div className="rating-bars">
            {[5, 4, 3, 2, 1].map(n => {
              const count = summary.ratingCounts[String(n)] ?? 0;
              const pct = (count / summary.responseCount) * 100;
              return <div key={n} className="rating-bar">
                <span>{n} ★</span>
                <div className="bar-track" role="img" aria-label={`${count} of ${summary.responseCount} rated ${n}`}><div className="bar-fill" style={{ width: `${pct}%` }} /></div>
                <span>{count}</span>
              </div>;
            })}
          </div>
          <p className="record-id" style={{ marginTop: 18 }}>{summary.eventId}</p>
        </>}
    </section>
  </div>;
}
