import { useState, type ChangeEvent, type FormEvent } from 'react';
import { Link } from 'react-router-dom';
import { submitFeedback } from '../api/feedbackApi';

const RATING_LABELS: Record<number, string> = { 1: 'Poor', 2: 'Fair', 3: 'Good', 4: 'Very good', 5: 'Excellent' };
const UUID = '[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}';
const EMPTY = { eventId: '', attendanceId: '', rating: 0, comment: '' };

export function SubmitFeedbackPage() {
  const [form, setForm] = useState(EMPTY);
  const [hovered, setHovered] = useState(0);
  const [submittedFor, setSubmittedFor] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);

  const setField = (field: 'eventId' | 'attendanceId' | 'comment') =>
    (e: ChangeEvent<HTMLInputElement | HTMLTextAreaElement>) => setForm(f => ({ ...f, [field]: e.target.value }));

  async function handleSubmit(e: FormEvent) {
    e.preventDefault();
    if (form.rating === 0) { setError('Choose a rating from one to five stars.'); return; }
    setError(null);
    setSubmitting(true);
    try {
      await submitFeedback(form.eventId.trim(), form.attendanceId.trim(), form.rating, form.comment.trim() || undefined);
      setSubmittedFor(form.eventId.trim());
    } catch (err: unknown) {
      setError(err instanceof Error ? err.message : 'Submission failed. Please try again.');
    } finally {
      setSubmitting(false);
    }
  }

  if (submittedFor) {
    return <section className="panel empty-state">
      <div className="success-mark" aria-hidden="true">✓</div>
      <h2>Thanks for your feedback</h2>
      <p>Your response has been recorded. Organizers will see it in the event’s summary.</p>
      <div className="form-actions" style={{ justifyContent: 'center' }}>
        <Link className="button secondary" to={`/summary?eventId=${submittedFor}`}>See the summary</Link>
        <button className="button ghost" onClick={() => { setForm(EMPTY); setSubmittedFor(null); }}>Give more feedback</button>
      </div>
    </section>;
  }

  const shown = hovered || form.rating;

  return <div className="workspace-grid">
    <section className="panel">
      <div className="panel-header"><div><h2>Your feedback</h2><p>One response for each event you attended.</p></div></div>
      {error && <p className="notice error" role="alert">{error}</p>}

      <form onSubmit={handleSubmit} className="stack">
        <label className="field">Event ID
          <input value={form.eventId} onChange={setField('eventId')} required pattern={UUID} placeholder="xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx" />
          <small>Find this on the event’s page in Club Events.</small>
        </label>

        <label className="field">Attendance ID
          <input value={form.attendanceId} onChange={setField('attendanceId')} required pattern={UUID} placeholder="xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx" />
          <small>Shown on your check-in confirmation.</small>
        </label>

        <fieldset className="field" style={{ border: 0, padding: 0, margin: 0 }}>
          <legend style={{ marginBottom: 7 }}>Rating{shown > 0 ? ` · ${RATING_LABELS[shown]}` : ''}</legend>
          <div className="star-row" onMouseLeave={() => setHovered(0)}>
            {[1, 2, 3, 4, 5].map(n => <button key={n} type="button" className={`star-btn${n <= shown ? ' filled' : ''}`}
              aria-pressed={form.rating === n} aria-label={`${n} star${n === 1 ? '' : 's'}, ${RATING_LABELS[n]}`}
              onMouseEnter={() => setHovered(n)} onFocus={() => setHovered(n)} onBlur={() => setHovered(0)}
              onClick={() => setForm(f => ({ ...f, rating: n }))}>★</button>)}
          </div>
        </fieldset>

        <label className="field">Comment (optional)
          <textarea value={form.comment} onChange={setField('comment')} maxLength={1000} rows={4} placeholder="What went well? What could be better?" />
          <small>{form.comment.length} / 1000 characters</small>
        </label>

        <div className="form-actions">
          <button type="submit" className="button primary" disabled={submitting}>{submitting ? 'Sending…' : 'Send feedback'}</button>
        </div>
      </form>
    </section>

    <section className="panel">
      <div className="panel-header"><div><h2>How it works</h2><p>Your feedback goes straight to the organizers.</p></div></div>
      <ul className="tips">
        <li><b>01</b><span>You can only rate events you checked in to. We confirm your attendance before saving.</span></li>
        <li><b>02</b><span>Each attendance gets one response, so think it over before you send it.</span></li>
        <li><b>03</b><span>Ratings appear in the public summary. Your name isn’t shown.</span></li>
      </ul>
    </section>
  </div>;
}
