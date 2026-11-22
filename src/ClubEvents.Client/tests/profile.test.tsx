import { afterEach, beforeEach, expect, it, vi } from 'vitest';
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react';
import ProfilePage from '../src/features/profile/ProfilePage';
const id = '11111111-1111-4111-8111-111111111111';
const auth = vi.hoisted(() => ({ session: null as null | { access_token: string; profile: { sub: string }; expired: boolean }, loading: false }));
vi.mock('../src/auth/AuthProvider', () => ({ useAuth: () => auth }));
function profile() { return { userId: id, hasPicture: true, pictureUrl: `/profiles/${id}/picture`, pictureContentType: 'image/png', updatedAt: '2026-11-22T18:00:00Z' }; }
function image() { return new Response(new Blob(['png-data'], { type: 'image/png' }), { headers: { 'Content-Type': 'image/png' } }); }
function json(body: unknown, status = 200) { return new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } }); }
beforeEach(() => {
  auth.session = { access_token: 'test-token', profile: { sub: id }, expired: false };
  vi.stubGlobal('fetch', vi.fn());
  vi.stubGlobal('URL', URL);
  URL.createObjectURL = vi.fn().mockReturnValue('blob:private-picture');
  URL.revokeObjectURL = vi.fn();
});
afterEach(() => { cleanup(); vi.unstubAllGlobals(); });
it('requires sign-in without requesting private data', () => {
  auth.session = null; render(<ProfilePage />);
  expect(screen.getByText(/Sign in to view/)).toBeTruthy(); expect(fetch).not.toHaveBeenCalled();
});
it('loads a private picture via bearer fetch without putting the token in its URL', async () => {
  vi.mocked(fetch).mockResolvedValueOnce(json(profile())).mockResolvedValueOnce(image());
  render(<ProfilePage />);
  expect((await screen.findByAltText('Your current profile picture') as HTMLImageElement).src).toBe('blob:private-picture');
  for (const [url, init] of vi.mocked(fetch).mock.calls) {
    expect(String(url)).not.toContain('test-token');
    expect(init?.headers).toMatchObject({ Authorization: 'Bearer test-token' });
    expect(init?.redirect).toBe('error'); expect(init?.cache).toBe('no-store');
  }
});
it('uploads multipart file then reloads the stored picture', async () => {
  vi.mocked(fetch).mockResolvedValueOnce(json({}, 404)).mockResolvedValueOnce(json(profile())).mockResolvedValueOnce(image());
  render(<ProfilePage />); await screen.findByText('No profile picture yet.');
  const file = new File(['png'], 'avatar.png', { type: 'image/png' });
  fireEvent.change(screen.getByLabelText('Choose picture'), { target: { files: [file] } });
  fireEvent.click(screen.getByRole('button', { name: 'Upload picture' }));
  await screen.findByText('Your profile picture was updated.');
  const [, init] = vi.mocked(fetch).mock.calls[1];
  expect(init?.method).toBe('PUT'); expect((init?.body as FormData).get('file')).toBe(file);
  expect(init?.headers).not.toHaveProperty('Content-Type');
});
it.each([[400, 'invalid_image', /valid, nonempty/], [400, 'unsupported_format', /Only JPEG/], [413, 'file_too_large', /larger than 2 MB/], [403, 'forbidden', /permission/], [503, 'storage_unavailable', /storage is unavailable/]])('shows safe upload failure %s/%s and retains the current picture', async (status, code, message) => {
  vi.mocked(fetch).mockResolvedValueOnce(json(profile())).mockResolvedValueOnce(image()).mockResolvedValueOnce(json({ code, title: 'secret-upstream-details' }, status));
  render(<ProfilePage />); await screen.findByAltText('Your current profile picture');
  fireEvent.change(screen.getByLabelText('Choose picture'), { target: { files: [new File(['png'], 'avatar.png', { type: 'image/png' })] } });
  fireEvent.click(screen.getByRole('button', { name: 'Upload picture' }));
  expect((await screen.findByRole('alert')).textContent).toMatch(message);
  expect(screen.getByAltText('Your current profile picture')).toBeTruthy();
  expect(screen.queryByText('Your profile picture was updated.')).toBeNull();
});
it.each([new File([], 'empty.png', { type: 'image/png' }), new File(['svg'], 'x.svg', { type: 'image/svg+xml' }), new File([new Uint8Array(2097153)], 'large.png', { type: 'image/png' })])('rejects invalid client file %s before uploading', async file => {
  vi.mocked(fetch).mockResolvedValueOnce(json({}, 404));
  render(<ProfilePage />); await screen.findByText('No profile picture yet.');
  fireEvent.change(screen.getByLabelText('Choose picture'), { target: { files: [file] } });
  fireEvent.click(screen.getByRole('button', { name: 'Upload picture' }));
  await screen.findByRole('alert'); expect(fetch).toHaveBeenCalledTimes(1);
});
it('revokes the picture and clears file state on sign-out', async () => {
  vi.mocked(fetch).mockResolvedValueOnce(json(profile())).mockResolvedValueOnce(image());
  const view = render(<ProfilePage />); await screen.findByAltText('Your current profile picture');
  auth.session = null; view.rerender(<ProfilePage />);
  expect(screen.queryByAltText('Your current profile picture')).toBeNull();
  expect(URL.revokeObjectURL).toHaveBeenCalledWith('blob:private-picture');
});
it('does not restore a picture when a pending response completes after sign-out', async () => {
  let resolve!: (r: Response) => void;
  vi.mocked(fetch).mockResolvedValueOnce(json(profile())).mockImplementationOnce(() => new Promise(r => { resolve = r; }));
  const view = render(<ProfilePage />); await waitFor(() => expect(fetch).toHaveBeenCalledTimes(2));
  auth.session = null; view.rerender(<ProfilePage />); resolve(image());
  await waitFor(() => expect(screen.getByText(/Sign in to view/)).toBeTruthy());
  expect(URL.createObjectURL).not.toHaveBeenCalled();
});
it('does not send a token to a picture URL supplied by a mismatched response', async () => {
  vi.mocked(fetch).mockResolvedValueOnce(json({ ...profile(), pictureUrl: 'https://attacker.example/image' }));
  render(<ProfilePage />); await screen.findByRole('alert'); expect(fetch).toHaveBeenCalledTimes(1);
});
it('clears private state when a different account signs in', async () => {
  vi.mocked(fetch).mockResolvedValueOnce(json(profile())).mockResolvedValueOnce(image()).mockResolvedValueOnce(json({}, 404));
  const view = render(<ProfilePage />); await screen.findByAltText('Your current profile picture');
  auth.session = { access_token: 'other-token', profile: { sub: '22222222-2222-4222-8222-222222222222' }, expired: false };
  view.rerender(<ProfilePage />); await screen.findByText('No profile picture yet.');
  expect(screen.queryByAltText('Your current profile picture')).toBeNull();
  expect(URL.revokeObjectURL).toHaveBeenCalled();
});

it('accepts the exact 2 MB client boundary and leaves image validation to the API', async () => {
  vi.mocked(fetch).mockResolvedValueOnce(json({}, 404)).mockResolvedValueOnce(json(profile())).mockResolvedValueOnce(image());
  render(<ProfilePage />); await screen.findByText('No profile picture yet.');
  fireEvent.change(screen.getByLabelText('Choose picture'), { target: { files: [new File([new Uint8Array(2097152)], 'boundary.png', { type: 'image/png' })] } });
  fireEvent.click(screen.getByRole('button', { name: 'Upload picture' }));
  await screen.findByText('Your profile picture was updated.');
  expect(vi.mocked(fetch).mock.calls[1][1]?.method).toBe('PUT');
});
