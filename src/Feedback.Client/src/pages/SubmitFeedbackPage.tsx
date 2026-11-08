import { useState } from 'react';
import { submitFeedback } from '../api/feedbackApi';

const STAR_LABELS: Record<number, string> = {
  1: 'Poor', 2: 'Fair', 3: 'Good', 4: 'Very good', 5: 'Excellent',
};

export function SubmitFeedbackPage() {
  const [form, setForm] = useState({
    eventId: '',
    attendanceId: '',
    rating: 0,
    comment: '',
  });
  const [hoveredStar, setHoveredStar] = useState(0);
  const [submitted, setSubmitted] = useState(false);
  const [error, setError]         = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);

  const setField = (field: string) =>
    (e: React.ChangeEvent<HTMLInputElement | HTMLTextAreaElement>) =>
      setForm(f => ({ ...f, [field]: e.target.value }));

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault();
    if (form.rating === 0) { setError('Please select a rating.'); return; }
    setError(null);
    setSubmitting(true);
    try {
      await submitFeedback(form.eventId, form.attendanceId, form.rating, form.comment || undefined);
      setSubmitted(true);
    } catch (err: unknown) {
      setError(err instanceof Error ? err.message : 'Submission failed — please try again.');
    } finally {
      setSubmitting(false);
    }
  }

  if (submitted) {
    return (
      <>
        <div className="page-header">
          <div className="page-title">Feedback submitted</div>
        </div>
        <div className="success-state">
          <div className="success-icon">✓</div>
          <div>
            <div style={{ fontWeight: 600, marginBottom: '0.25rem' }}>Thank you for your feedback.</div>
            <div style={{ fontSize: '0.875rem', color: 'var(--muted)' }}>Your response has been recorded.</div>
          </div>
          <button
            className="btn btn-ghost"
            onClick={() => { setForm({ eventId: '', attendanceId: '', rating: 0, comment: '' }); setSubmitted(false); }}
          >
            Submit another
          </button>
        </div>
      </>
    );
  }

  const displayStar = hoveredStar || form.rating;

  return (
    <>
      <div className="page-header">
        <div>
          <div className="page-title">Submit feedback</div>
          <div className="page-subtitle">Rate your experience at a club event.</div>
        </div>
      </div>

      {error && <div className="alert alert-error">{error}</div>}

      <form onSubmit={handleSubmit} className="form-stack">
        <div className="field">
          <label htmlFor="eventId">Event ID</label>
          <input
            id="eventId"
            value={form.eventId}
            onChange={setField('eventId')}
            required
            pattern="[0-9a-fA-F\-]{36}"
            placeholder="xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx"
          />
          <span className="hint">The UUID of the event from your registration confirmation.</span>
        </div>

        <div className="field">
          <label htmlFor="attendanceId">Attendance ID</label>
          <input
            id="attendanceId"
            value={form.attendanceId}
            onChange={setField('attendanceId')}
            required
            pattern="[0-9a-fA-F\-]{36}"
            placeholder="xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx"
          />
          <span className="hint">Your attendance record ID from the registration system.</span>
        </div>

        <div className="field">
          <div className="star-label">
            Rating{displayStar > 0 ? ` — ${STAR_LABELS[displayStar]}` : ''}
          </div>
          <div
            className="star-row"
            onMouseLeave={() => setHoveredStar(0)}
          >
            {[1, 2, 3, 4, 5].map(n => (
              <button
                key={n}
                type="button"
                className={`star-btn${n <= displayStar ? ' filled' : ''}`}
                onMouseEnter={() => setHoveredStar(n)}
                onClick={() => setForm(f => ({ ...f, rating: n }))}
                aria-label={`${n} star${n !== 1 ? 's' : ''}`}
              >
                ★
              </button>
            ))}
          </div>
        </div>

        <div className="field">
          <label htmlFor="comment">Comment <span style={{ fontWeight: 400, color: 'var(--muted)' }}>(optional)</span></label>
          <textarea
            id="comment"
            value={form.comment}
            onChange={setField('comment')}
            maxLength={1000}
            rows={4}
            placeholder="Share what went well or what could be improved…"
            style={{ resize: 'vertical' }}
          />
          <span className="hint">{form.comment.length}/1000 characters</span>
        </div>

        <div style={{ paddingTop: '0.25rem' }}>
          <button type="submit" className="btn btn-primary" disabled={submitting}>
            {submitting ? 'Submitting…' : 'Submit feedback'}
          </button>
        </div>
      </form>
    </>
  );
}
