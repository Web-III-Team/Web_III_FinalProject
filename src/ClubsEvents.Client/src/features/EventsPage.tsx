import { useEffect, useRef, useState, type FormEvent } from 'react';
import { ApiError, errorMessage } from '../api/client';
import { isUuid, type Actor, type EventContent, type EventRecord, type WorkspaceApi } from '../api/types';

interface Fields { title: string; description: string; startsAt: string; endsAt: string }
const emptyFields = (): Fields => ({ title: '', description: '', startsAt: '', endsAt: '' });

/** Converts a stored instant to the browser's local datetime input value. */
function localInput(value: string): string {
  const date = new Date(value);
  if (!Number.isFinite(date.getTime())) return '';
  const pad = (part: number, width = 2) => String(part).padStart(width, '0');
  const base = `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}T${pad(date.getHours())}:${pad(date.getMinutes())}:${pad(date.getSeconds())}`;
  return date.getMilliseconds() ? `${base}.${pad(date.getMilliseconds(), 3)}` : base;
}

function fieldsFor(event: EventRecord): Fields {
  return { title: event.title, description: event.description || '', startsAt: localInput(event.startsAt), endsAt: localInput(event.endsAt) };
}

function exactLocalTime(input: string, date: Date): boolean {
  const parts = /^(\d{4})-(\d{2})-(\d{2})T(\d{2}):(\d{2})(?::(\d{2})(?:\.(\d{1,3}))?)?$/.exec(input);
  if (!parts) return false;
  const [, year, month, day, hour, minute, second = '0', fraction = '0'] = parts;
  return date.getFullYear() === Number(year) && date.getMonth() + 1 === Number(month) &&
    date.getDate() === Number(day) && date.getHours() === Number(hour) &&
    date.getMinutes() === Number(minute) && date.getSeconds() === Number(second) &&
    date.getMilliseconds() === Number(fraction.padEnd(3, '0'));
}

function contentFor(fields: Fields, baseline?: EventRecord): EventContent | string {
  const title = fields.title.trim();
  const description = fields.description.trim() || null;
  if (!title || title.length > 200 || /[\u0000-\u001f\u007f-\u009f]/.test(title))
    return 'Enter an event title of 1–200 characters without control characters.';
  if (description && (description.length > 2000 || description.includes('\0')))
    return 'Keep the description within 2,000 characters without NUL characters.';
  const start = new Date(fields.startsAt);
  const end = new Date(fields.endsAt);
  if (!fields.startsAt || !fields.endsAt || !Number.isFinite(start.getTime()) || !Number.isFinite(end.getTime()))
    return 'Choose a start and end time.';
  const startUnchanged = baseline && fields.startsAt === localInput(baseline.startsAt);
  const endUnchanged = baseline && fields.endsAt === localInput(baseline.endsAt);
  if ((!startUnchanged && !exactLocalTime(fields.startsAt, start)) || (!endUnchanged && !exactLocalTime(fields.endsAt, end)))
    return 'This local time does not exist in your timezone. Choose another time.';
  const unchangedSchedule = baseline && fields.startsAt === localInput(baseline.startsAt) && fields.endsAt === localInput(baseline.endsAt);
  if (!unchangedSchedule && end.getTime() <= start.getTime()) return 'The end time must be after the start time.';
  return {
    title, description,
    // Preserve any server microseconds when an existing schedule has not been edited.
    startsAt: baseline && fields.startsAt === localInput(baseline.startsAt) ? baseline.startsAt : start.toISOString(),
    endsAt: baseline && fields.endsAt === localInput(baseline.endsAt) ? baseline.endsAt : end.toISOString(),
  };
}

function dateLabel(value: string): string {
  const date = new Date(value);
  return Number.isFinite(date.getTime())
    ? new Intl.DateTimeFormat(undefined, { dateStyle: 'medium', timeStyle: 'short' }).format(date)
    : 'Unavailable';
}

/** Event feature views depend only on a verified actor and the public REST adapter. */
export function EventsPage({ api, actor, initialClubId = '' }: { api: WorkspaceApi; actor: Actor; initialClubId?: string }) {
  const [clubId, setClubId] = useState(initialClubId);
  const [createFields, setCreateFields] = useState<Fields>(emptyFields);
  const [lookupId, setLookupId] = useState('');
  const [event, setEvent] = useState<EventRecord | null>(null);
  const [editFields, setEditFields] = useState<Fields>(emptyFields);
  const [busy, setBusy] = useState(false);
  const [notice, setNotice] = useState<{ kind: 'error' | 'success'; message: string } | null>(null);
  const [reloadNeeded, setReloadNeeded] = useState(false);
  const request = useRef(0);
  const busyRef = useRef(false);
  const writer = actor.role === 'organizer' || actor.role === 'staff';
  const owner = !!event && event.organizerId.toLowerCase() === actor.id.toLowerCase();
  const editable = writer && owner && event?.status === 'draft';
  const dirty = !!event && JSON.stringify(editFields) !== JSON.stringify(fieldsFor(event));

  useEffect(() => {
    request.current += 1;
    busyRef.current = false;
    setEvent(null); setEditFields(emptyFields()); setCreateFields(emptyFields()); setLookupId('');
    setClubId('');
    setNotice(null); setReloadNeeded(false); setBusy(false);
    return () => { request.current += 1; busyRef.current = false; };
  }, [actor.id, actor.role]);

  useEffect(() => { if (initialClubId) setClubId(initialClubId); }, [initialClubId]);

  function acceptRecord(record: EventRecord) {
    setEvent(record); setEditFields(fieldsFor(record)); setLookupId(record.id); setReloadNeeded(false);
  }

  async function perform<T>(operation: () => Promise<T>, success: (value: T) => void, mayConflict = false) {
    if (busyRef.current) return;
    busyRef.current = true;
    const ticket = ++request.current;
    setBusy(true); setNotice(null);
    try {
      const value = await operation();
      if (ticket === request.current) success(value);
    } catch (error) {
      if (ticket === request.current) {
        setNotice({ kind: 'error', message: errorMessage(error) });
        if (mayConflict && error instanceof ApiError && error.status === 409) setReloadNeeded(true);
      }
    } finally {
      if (ticket === request.current) { busyRef.current = false; setBusy(false); }
    }
  }

  function invalid(message: string) { setNotice({ kind: 'error', message }); }

  function findEvent(submission: FormEvent) {
    submission.preventDefault();
    if (busyRef.current) return;
    if (!isUuid(lookupId.trim())) { invalid('Enter a valid event ID.'); return; }
    const id = lookupId.trim();
    setEvent(null); setEditFields(emptyFields());
    void perform(() => api.getEvent(id), (record) => { acceptRecord(record); });
  }

  function createEvent(submission: FormEvent) {
    submission.preventDefault();
    if (!writer || busyRef.current) return;
    if (!isUuid(clubId.trim())) { invalid('Enter a valid club ID.'); return; }
    if (!isUuid(actor.id)) { invalid('Your account is not ready to manage events. Contact your team administrator.'); return; }
    const content = contentFor(createFields);
    if (typeof content === 'string') { invalid(content); return; }
    void perform(() => api.createEvent({ ...content, clubId: clubId.trim(), organizerId: actor.id }), (record) => {
      acceptRecord(record); setCreateFields(emptyFields());
      setNotice({ kind: 'success', message: 'Draft created. Review its details before publishing.' });
    });
  }

  function saveEvent(submission: FormEvent) {
    submission.preventDefault();
    if (!event || !editable || busyRef.current || reloadNeeded) return;
    const content = contentFor(editFields, event);
    if (typeof content === 'string') { invalid(content); return; }
    const current = event;
    void perform(() => api.updateEvent(current.id, { ...content, version: current.version }), (record) => {
      acceptRecord(record); setNotice({ kind: 'success', message: 'Draft changes saved.' });
    }, true);
  }

  function changeStatus(action: 'publish' | 'cancel') {
    if (!event || !writer || !owner || busyRef.current || dirty || reloadNeeded) return;
    if (action === 'publish' && event.status !== 'draft') return;
    if (action === 'cancel' && event.status === 'cancelled') return;
    const current = event;
    void perform(() => action === 'publish' ? api.publishEvent(current.id, current.version) : api.cancelEvent(current.id, current.version), (record) => {
      acceptRecord(record);
      setNotice({ kind: 'success', message: action === 'publish' ? 'Event published. It is ready for registration setup.' : 'Event cancelled. Room bookings and registrations must be managed separately.' });
    }, true);
  }

  function reloadEvent() {
    if (!event || busyRef.current) return;
    const id = event.id;
    void perform(() => api.getEvent(id), (record) => {
      acceptRecord(record); setNotice({ kind: 'success', message: 'Latest event details loaded.' });
    });
  }

  function contentInputs(fields: Fields, setFields: (value: Fields) => void, editing: boolean) {
    const prefix = editing ? 'edit' : 'new';
    return <>
      <div className="field span-2"><label htmlFor={`${prefix}-title`}>{editing ? 'Edit event title' : 'Event title'}</label>
        <input id={`${prefix}-title`} value={fields.title} onChange={(e) => setFields({ ...fields, title: e.target.value })} required maxLength={200} disabled={busy} placeholder="Give your event a clear title" /></div>
      <div className="field span-2"><label htmlFor={`${prefix}-description`}>{editing ? 'Edit description' : 'Description'}</label>
        <textarea id={`${prefix}-description`} value={fields.description} onChange={(e) => setFields({ ...fields, description: e.target.value })} maxLength={2000} rows={3} disabled={busy} placeholder="What should attendees know? (optional)" /></div>
      <div className="field"><label htmlFor={`${prefix}-start`}>{editing ? 'Edit starts at (local time)' : 'Starts at (local time)'}</label>
        <input id={`${prefix}-start`} type="datetime-local" step="any" value={fields.startsAt} onChange={(e) => setFields({ ...fields, startsAt: e.target.value })} required disabled={busy} /></div>
      <div className="field"><label htmlFor={`${prefix}-end`}>{editing ? 'Edit ends at (local time)' : 'Ends at (local time)'}</label>
        <input id={`${prefix}-end`} type="datetime-local" step="any" value={fields.endsAt} onChange={(e) => setFields({ ...fields, endsAt: e.target.value })} required disabled={busy} /></div>
    </>;
  }

  return <div className="stack" aria-busy={busy}>
    <div className="section-heading"><div><p className="eyebrow">Event planning</p><h2>Make the next gathering happen.</h2></div><p className="muted">Plan a draft, check the details, then publish.</p></div>
    {notice && <div className={`notice ${notice.kind}`} role={notice.kind === 'error' ? 'alert' : 'status'}>{notice.message}
      {reloadNeeded && <button type="button" className="button secondary" onClick={reloadEvent} disabled={busy}>Reload event</button>}
    </div>}
    <div className="workspace-grid">
      <section className="panel" aria-labelledby="find-event-heading"><div className="panel-header"><p className="eyebrow">Find a record</p><h3 id="find-event-heading">Open an event</h3></div>
        <p className="muted">Use an event ID to see its latest details and status.</p>
        <form onSubmit={findEvent} className="stack"><div className="field"><label htmlFor="event-lookup">Event ID</label><input id="event-lookup" value={lookupId} onChange={(e) => setLookupId(e.target.value)} placeholder="Paste an event ID" required disabled={busy} spellCheck={false} autoComplete="off" /></div>
          <div className="form-actions"><button className="button secondary" disabled={busy}>{busy ? 'Working…' : 'Find event'}</button></div></form>
        {!event && <div className="empty-state"><span aria-hidden="true">↗</span><p>No event open yet.</p><small>Open an existing event{writer ? ' or create a draft below' : ' to view a published gathering'}.</small></div>}
      </section>
      {writer ? <section className="panel" aria-labelledby="new-event-heading"><div className="panel-header"><p className="eyebrow">Start something</p><h3 id="new-event-heading">Create an event draft</h3></div>
        <p className="muted">Your club must be active, with you assigned as an organizer. Times use your local timezone.</p>
        <form onSubmit={createEvent} className="stack"><div className="field-grid">
          <div className="field span-2"><label htmlFor="new-club-id">Club ID</label><input id="new-club-id" value={clubId} onChange={(e) => setClubId(e.target.value)} required disabled={busy} placeholder="Paste your club ID" spellCheck={false} autoComplete="off" /></div>
          <div className="field span-2"><label htmlFor="new-organizer-id">Organizer ID</label><input id="new-organizer-id" value={actor.id} readOnly className="record-id" /><small>Your signed-in identity is used for ownership.</small></div>
          {contentInputs(createFields, setCreateFields, false)}
        </div><div className="form-actions"><button className="button primary" disabled={busy}>{busy ? 'Working…' : 'Create draft'}</button></div></form>
      </section> : <section className="panel"><div className="panel-header"><p className="eyebrow">Find your next gathering</p><h3>Published events, at a glance.</h3></div><p className="muted">Open a shared event ID to view its schedule and details. Event creation is available to assigned organizers.</p></section>}
    </div>
    {event && <section className="panel" aria-labelledby="event-detail-heading"><div className="panel-header"><div><p className="eyebrow">Event details · Revision {event.version}</p><h3 id="event-detail-heading">{event.title}</h3></div><span className={`badge ${event.status}`}>{event.status}</span></div>
      <dl className="detail-list"><div><dt>Event ID</dt><dd className="record-id">{event.id}</dd></div><div><dt>Club ID</dt><dd className="record-id">{event.clubId}</dd></div><div><dt>Organizer ID</dt><dd className="record-id">{event.organizerId}</dd></div><div><dt>Starts · local time</dt><dd>{dateLabel(event.startsAt)}</dd></div><div><dt>Ends · local time</dt><dd>{dateLabel(event.endsAt)}</dd></div></dl>
      {editable ? <form onSubmit={saveEvent} className="stack"><div className="field-grid">{contentInputs(editFields, setEditFields, true)}</div><div className="form-actions"><button className="button secondary" disabled={busy || !dirty || reloadNeeded}>{busy ? 'Working…' : 'Save changes'}</button>{dirty && <button type="button" className="button ghost" disabled={busy} onClick={() => setEditFields(fieldsFor(event))}>Discard changes</button>}</div></form>
        : <div className="stack">{event.description && <p style={{ whiteSpace: 'pre-wrap' }}>{event.description}</p>}{!owner && <p className="notice info">Only this event’s organizer can make changes.</p>}{event.status === 'cancelled' && <p className="notice info">This event is cancelled and cannot be edited or published.</p>}</div>}
      {writer && owner && event.status !== 'cancelled' && <div className="stack"><div className="form-actions">{event.status === 'draft' && <button type="button" className="button primary" disabled={busy || dirty || reloadNeeded} onClick={() => changeStatus('publish')}>Publish event</button>}<button type="button" className="button danger" disabled={busy || dirty || reloadNeeded} onClick={() => changeStatus('cancel')}>Cancel event</button></div>{dirty && <p className="muted">Save or discard your changes before publishing or cancelling.</p>}</div>}
    </section>}
  </div>;
}
