import { useEffect, useRef, useState, type FormEvent } from 'react';
import { useAuth } from '../../auth/AuthProvider';
import { getPicture, getProfile, maxPictureBytes, uploadPicture, validUserId, type Profile } from './profileApi';

export default function ProfilePage() {
  const { session, loading } = useAuth();
  const userId = session?.profile.sub || '';
  if (!session || session.expired) return <section><h1>Your profile</h1><p>Sign in to view or upload your profile picture.</p></section>;
  if (!validUserId(userId)) return <section><h1>Your profile</h1><p role="alert">Sign in again to verify your account.</p></section>;
  // Remount private state on account/token changes, including sign-out and renewal.
  return <SignedInProfile key={userId + ':' + session.access_token} userId={userId} token={session.access_token} authLoading={loading} />;
}
function SignedInProfile({ userId, token, authLoading }: { userId: string; token: string; authLoading: boolean }) {
  const [profile, setProfile] = useState<Profile | null>(null);
  const [picture, setPicture] = useState<string | null>(null);
  const [file, setFile] = useState<File | null>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [message, setMessage] = useState<string | null>(null);
  const activeRequest = useRef<AbortController | null>(null);
  const objectUrl = useRef<string | null>(null);
  const input = useRef<HTMLInputElement | null>(null);
  function clearPicture() {
    if (objectUrl.current) URL.revokeObjectURL(objectUrl.current);
    objectUrl.current = null;
    setPicture(null);
  }
  async function load(upload?: File) {
    activeRequest.current?.abort();
    const controller = new AbortController();
    activeRequest.current = controller;
    setBusy(true); setError(null); setMessage(null);
    try {
      const result = upload ? await uploadPicture(userId, token, upload, controller.signal)
        : await getProfile(userId, token, controller.signal);
      if (controller.signal.aborted) return;
      setProfile(result);
      if (result?.hasPicture) {
        const blob = await getPicture(userId, token, controller.signal);
        if (controller.signal.aborted) return;
        clearPicture();
        objectUrl.current = URL.createObjectURL(blob);
        setPicture(objectUrl.current);
      } else clearPicture();
      if (upload) {
        setFile(null);
        if (input.current) input.current.value = '';
        setMessage('Your profile picture was updated.');
      }
    } catch (failure) {
      if (!controller.signal.aborted) {
        setError(failure instanceof Error ? failure.message : 'Unable to load your profile.');
      }
    } finally { if (!controller.signal.aborted) setBusy(false); }
  }
  useEffect(() => {
    void load();
    return () => {
      activeRequest.current?.abort();
      if (objectUrl.current) URL.revokeObjectURL(objectUrl.current);
      objectUrl.current = null;
    };
    // Identity and token changes remount this component.
  }, []);
  function submit(event: FormEvent) {
    event.preventDefault();
    if (!file || busy || authLoading) return;
    if (!['image/jpeg', 'image/png'].includes(file.type)) { setError('Only JPEG and PNG images are supported.'); return; }
    if (!file.size) { setError('Choose a valid, nonempty JPEG or PNG image.'); return; }
    if (file.size > maxPictureBytes) { setError('Image is larger than 2 MB.'); return; }
    void load(file);
  }
  return <section>
    <h1>Your profile</h1>
    <p className="intro">Choose a picture for your account. Sign in on another device to see the same saved picture.</p>
    <div className="status-card">
      <h2>Profile picture</h2>
      {picture && <img className="profile-picture" src={picture} alt="Your current profile picture" />}
      {!picture && !busy && !error && <p>No profile picture yet.</p>}
      {profile && <p className="muted">Last updated: <time dateTime={profile.updatedAt}>{new Date(profile.updatedAt).toLocaleString()}</time></p>}
      <button className="secondary" disabled={busy || authLoading} onClick={() => void load()}>Refresh profile</button>
      <form onSubmit={submit}>
        <p><label htmlFor="profile-picture">Choose picture</label></p>
        <input ref={input} id="profile-picture" type="file" accept="image/jpeg,image/png" disabled={busy || authLoading}
          aria-describedby="picture-rules" onChange={event => { setFile(event.target.files?.[0] || null); setError(null); setMessage(null); }} />
        <p id="picture-rules" className="muted">JPEG or PNG, up to 2 MB. Your picture is private to your account.</p>
        <button className="secondary" type="submit" disabled={!file || busy || authLoading}>Upload picture</button>
      </form>
      {busy && <p role="status">Updating your profile…</p>}
      {message && <p role="status">{message}</p>}
      {error && <p className="auth-error" role="alert">{error}</p>}
    </div>
  </section>;
}
