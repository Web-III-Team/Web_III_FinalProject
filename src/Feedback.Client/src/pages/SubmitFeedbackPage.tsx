import { useState } from 'react';
import { submitFeedback } from '../api/feedbackApi';

export function SubmitFeedbackPage() {
  const [form, setForm] = useState({ eventId: '', attendanceId: '', rating: 5, comment: '' });
  const [success, setSuccess] = useState(false);
  const [error, setError]     = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault();
    setError(null);
    setSubmitting(true);
    try {
      await submitFeedback(form.eventId, form.attendanceId, form.rating, form.comment || undefined);
      setSuccess(true);
    } catch (err: unknown) {
      setError(err instanceof Error ? err.message : 'Unknown error');
    } finally {
      setSubmitting(false);
    }
  }

  const set = (field: string) => (e: React.ChangeEvent<HTMLInputElement | HTMLTextAreaElement>) =>
    setForm(f => ({ ...f, [field]: field === 'rating' ? Number(e.target.value) : e.target.value }));

  if (success) return <p style={{ color: 'green' }}>✓ Feedback submitted! Thank you.</p>;

  return (
    <div>
      <h2>Submit Feedback</h2>
      {error && <p style={{ color: 'red' }}>{error}</p>}
      <form onSubmit={handleSubmit} style={{ display: 'grid', gap: '0.75rem', maxWidth: 420 }}>
        <label>
          Event ID (UUID)
          <input value={form.eventId} onChange={set('eventId')} required pattern="[0-9a-fA-F-]{36}" style={input} />
        </label>
        <label>
          Attendance ID (UUID)
          <input value={form.attendanceId} onChange={set('attendanceId')} required pattern="[0-9a-fA-F-]{36}" style={input} />
        </label>
        <label>
          Rating (1–5)
          <input type="number" min={1} max={5} value={form.rating} onChange={set('rating')} required style={input} />
        </label>
        <label>
          Comment (optional, max 1000 chars)
          <textarea value={form.comment} onChange={set('comment')} maxLength={1000} rows={3} style={{ ...input, resize: 'vertical' }} />
        </label>
        <button type="submit" disabled={submitting}>{submitting ? 'Submitting…' : 'Submit Feedback'}</button>
      </form>
    </div>
  );
}

const input: React.CSSProperties = { display: 'block', width: '100%', marginTop: '0.25rem', padding: '0.4rem' };
