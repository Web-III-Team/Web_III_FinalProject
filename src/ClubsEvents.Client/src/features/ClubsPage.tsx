import { useEffect, useRef, useState, type FormEvent } from 'react';
import { errorMessage } from '../api/client';
import { isUuid, type Actor, type Club, type Eligibility, type WorkspaceApi } from '../api/types';

interface ClubsPageProps {
  api: WorkspaceApi;
  actor: Actor;
  onUseClub?: (id: string) => void;
}

/** Club Registry forms consume only the public REST adapter. */
export function ClubsPage({ api, actor, onUseClub }: ClubsPageProps) {
  const [lookupId, setLookupId] = useState('');
  const [name, setName] = useState('');
  const [organizerId, setOrganizerId] = useState('');
  const [eligibilityId, setEligibilityId] = useState(actor.id);
  const [club, setClub] = useState<Club | null>(null);
  const [eligibility, setEligibility] = useState<Eligibility | null>(null);
  const [busyAction, setBusyAction] = useState<string | null>(null);
  const [error, setError] = useState('');
  const [success, setSuccess] = useState('');
  const sequence = useRef(0);
  const pending = useRef(false);
  const busy = busyAction !== null;
  const canRead = actor.role === 'student' || actor.role === 'organizer' || actor.role === 'staff';
  const canManage = actor.role === 'staff';
  const canPlan = actor.role === 'organizer' || canManage;

  // Reusable views must not retain another account's records or pending responses.
  useEffect(() => {
    sequence.current += 1;
    pending.current = false;
    setBusyAction(null);
    setClub(null);
    setEligibility(null);
    setLookupId('');
    setName('');
    setOrganizerId('');
    setEligibilityId(actor.id);
    setError('');
    setSuccess('');
    return () => { sequence.current += 1; };
  }, [actor.id, actor.role]);

  function reject(message: string) {
    setError(message);
    setSuccess('');
  }

  async function perform(action: string, operation: (isCurrent: () => boolean) => Promise<void>) {
    if (pending.current) return;
    pending.current = true;
    const request = ++sequence.current;
    const isCurrent = () => sequence.current === request;
    setBusyAction(action);
    setError('');
    setSuccess('');
    try { await operation(isCurrent); }
    catch (failure) { if (isCurrent()) setError(errorMessage(failure)); }
    finally {
      if (isCurrent()) {
        pending.current = false;
        setBusyAction(null);
      }
    }
  }

  function loadClub(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!canRead || pending.current) return;
    const id = lookupId.trim();
    if (!isUuid(id)) { reject('Enter a valid club ID.'); return; }
    setClub(null);
    setEligibility(null);
    void perform('load', async (isCurrent) => {
      const result = await api.getClub(id);
      if (!isCurrent()) return;
      setClub(result);
      setLookupId(result.id);
      setOrganizerId('');
      setSuccess('Club loaded.');
    });
  }

  function createClub(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!canManage || pending.current) return;
    const displayName = name.trim();
    if (!displayName || displayName.length > 100 || /[\u0000-\u001f\u007f-\u009f]/.test(displayName)) {
      reject('Enter a club name of 1–100 characters without control characters.');
      return;
    }
    void perform('create', async (isCurrent) => {
      const result = await api.createClub(displayName);
      if (!isCurrent()) return;
      setClub(result);
      setLookupId(result.id);
      setEligibility(null);
      setOrganizerId('');
      setName('');
      setSuccess('Club created. Assign an organizer to start planning events.');
    });
  }

  function assignOrganizer(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!club || !canManage || pending.current) return;
    const id = organizerId.trim();
    if (!isUuid(id)) { reject('Enter a valid organizer ID.'); return; }
    const clubId = club.id;
    void perform('assign', async (isCurrent) => {
      await api.assignOrganizer(clubId, id);
      if (!isCurrent()) return;
      setEligibility(null);
      setEligibilityId(id);
      setOrganizerId('');
      setSuccess('Organizer assigned. You can check their eligibility below.');
    });
  }

  function changeStatus() {
    if (!club || !canManage || pending.current) return;
    const clubId = club.id;
    const desiredStatus = !club.isActive;
    void perform('status', async (isCurrent) => {
      const result = await api.setClubStatus(clubId, desiredStatus);
      if (!isCurrent()) return;
      setClub(result);
      setEligibility(null);
      setSuccess(result.isActive ? 'Club activated.' : 'Club deactivated. Organizer assignments have been kept.');
    });
  }

  function checkEligibility(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!club || !canRead || pending.current) return;
    const id = eligibilityId.trim();
    if (!isUuid(id)) { reject('Enter a valid organizer ID to check.'); return; }
    const clubId = club.id;
    setEligibility(null);
    void perform('eligibility', async (isCurrent) => {
      const result = await api.getEligibility(clubId, id);
      if (!isCurrent()) return;
      setEligibility(result);
      setClub((current) => current?.id === result.clubId ? { ...current, isActive: result.isActive } : current);
    });
  }

  if (!canRead) {
    return <section className="panel"><h2>Club access</h2><p className="muted">Your account does not have access to club records. Contact your team administrator.</p></section>;
  }

  return (
    <div className="stack" aria-busy={busy}>
      <div className="section-heading">
        <div><p className="eyebrow">CLUB REGISTRY</p><h2>A home for your community.</h2></div>
        <p className="muted">Find a club, check organizer access, and get the next event started.</p>
      </div>

      {error && <div className="notice error" role="alert">{error}</div>}
      {success && <div className="notice success" role="status">{success}</div>}

      <div className="workspace-grid">
        <section className="panel" aria-labelledby="find-club-heading">
          <div className="panel-header"><div><p className="eyebrow">OPEN A RECORD</p><h3 id="find-club-heading">Find a club</h3></div></div>
          <p className="muted">Use the club ID shared by your organizer or staff member.</p>
          <form onSubmit={loadClub} className="stack">
            <div className="field"><label htmlFor="club-lookup-id">Club ID</label><input id="club-lookup-id" value={lookupId} onChange={(event) => setLookupId(event.target.value)} placeholder="Paste the club ID" autoComplete="off" spellCheck={false} required disabled={busy} /></div>
            <div className="form-actions"><button className="button primary" type="submit" disabled={busy}>{busyAction === 'load' ? 'Loading club…' : 'Load club'}</button></div>
          </form>
        </section>

        {canManage ? (
          <section className="panel" aria-labelledby="create-club-heading">
            <div className="panel-header"><div><p className="eyebrow">BUILD SOMETHING TOGETHER</p><h3 id="create-club-heading">Create a club</h3></div></div>
            <p className="muted">Give a new community its own space. Club names must be unique.</p>
            <form onSubmit={createClub} className="stack">
              <div className="field"><label htmlFor="club-name">Club name</label><input id="club-name" value={name} onChange={(event) => setName(event.target.value)} maxLength={100} autoComplete="off" required disabled={busy} /></div>
              <div className="form-actions"><button className="button primary" type="submit" disabled={busy}>{busyAction === 'create' ? 'Creating…' : 'Create club'}</button></div>
            </form>
          </section>
        ) : (
          <section className="panel" aria-labelledby="club-access-heading">
            <p className="eyebrow">YOUR NEXT EVENT STARTS HERE</p><h3 id="club-access-heading">Know where you stand.</h3>
            <p className="muted">Open a club to see its status and check whether an organizer is assigned. Staff maintain club details and assignments.</p>
            <p className="muted">An active club and an organizer assignment are both needed to create or publish an event.</p>
          </section>
        )}
      </div>

      {club ? (
        <section className="panel record-card" aria-labelledby="club-record-heading">
          <div className="panel-header">
            <div><p className="eyebrow">CLUB RECORD</p><h3 id="club-record-heading">{club.name}</h3><p className="record-id">{club.id}</p></div>
            <span className={`badge ${club.isActive ? 'active' : 'inactive'}`}>{club.isActive ? 'Active' : 'Inactive'}</span>
          </div>
          <div className="form-actions">
            {canPlan && onUseClub && <button className="button primary" type="button" onClick={() => onUseClub(club.id)} disabled={busy || !club.isActive}>Plan an event</button>}
            {canManage && <button className={`button ${club.isActive ? 'secondary' : 'primary'}`} type="button" onClick={changeStatus} disabled={busy}>{busyAction === 'status' ? 'Updating…' : club.isActive ? 'Deactivate club' : 'Activate club'}</button>}
          </div>
          {!club.isActive && <p className="muted">This club is inactive. Its organizer assignments remain in place, but new events cannot be created or published.</p>}

          <div className="workspace-grid">
            {canManage && (
              <section aria-labelledby="assign-organizer-heading">
                <h4 id="assign-organizer-heading">Assign an organizer</h4>
                <p className="muted">Add an existing organizer’s account ID to this club.</p>
                <form onSubmit={assignOrganizer} className="stack">
                  <div className="field"><label htmlFor="club-organizer-id">Organizer ID</label><input id="club-organizer-id" value={organizerId} onChange={(event) => setOrganizerId(event.target.value)} autoComplete="off" spellCheck={false} required disabled={busy} /></div>
                  <div className="form-actions"><button className="button secondary" type="submit" disabled={busy}>{busyAction === 'assign' ? 'Assigning…' : 'Assign organizer'}</button></div>
                </form>
              </section>
            )}
            <section aria-labelledby="eligibility-heading">
              <h4 id="eligibility-heading">Check organizer access</h4>
              <p className="muted">Check club status and membership for a specific organizer.</p>
              <form onSubmit={checkEligibility} className="stack">
                <div className="field"><label htmlFor="club-eligibility-id">Organizer ID to check</label><input id="club-eligibility-id" value={eligibilityId} onChange={(event) => { setEligibilityId(event.target.value); setEligibility(null); }} autoComplete="off" spellCheck={false} required disabled={busy} /></div>
                <div className="form-actions"><button className="button secondary" type="submit" disabled={busy}>{busyAction === 'eligibility' ? 'Checking…' : 'Check eligibility'}</button></div>
              </form>
              {eligibility && (
                <div className={`notice ${eligibility.isActive && eligibility.isOrganizer ? 'success' : 'info'}`} role="status">
                  <strong>{eligibility.isActive && eligibility.isOrganizer ? 'Ready to plan an event' : 'Event access needs attention'}</strong>
                  <dl className="detail-list"><div><dt>Club status</dt><dd>{eligibility.isActive ? 'Active' : 'Inactive'}</dd></div><div><dt>Organizer assignment</dt><dd>{eligibility.isOrganizer ? 'Assigned' : 'Not assigned'}</dd></div></dl>
                  <p className="record-id">Organizer: {eligibility.organizerId}</p>
                </div>
              )}
            </section>
          </div>
        </section>
      ) : (
        <section className="panel empty-state"><p className="eyebrow">READY WHEN YOU ARE</p><h3>Open a club to see more.</h3><p className="muted">Its details and organizer access will appear here.</p></section>
      )}
    </div>
  );
}
