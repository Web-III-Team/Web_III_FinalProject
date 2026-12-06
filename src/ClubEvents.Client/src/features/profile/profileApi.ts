import { serviceUrl } from '../../config';
export type Profile = {
  userId: string; hasPicture: boolean; pictureUrl: string | null;
  pictureContentType: string | null; updatedAt: string;
};
export const maxPictureBytes = 2_097_152;
const uuid = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;
export function validUserId(id: string): boolean {
  return uuid.test(id) && id !== '00000000-0000-0000-0000-000000000000';
}
function endpoint(userId: string, picture = false): URL {
  if (!validUserId(userId)) throw new Error('Sign in again to verify your account.');
  const base = new URL(serviceUrl('VITE_PROFILE_API_URL', 5107));
  const local = import.meta.env.DEV && base.protocol === 'http:' && base.hostname === 'localhost';
  if ((base.protocol !== 'https:' && !local) || base.username || base.password || base.search || base.hash)
    throw new Error('The profile service needs a secure, configured address.');
  return new URL(`/profiles/${userId}${picture ? '/picture' : ''}`, base);
}
async function request(userId: string, token: string, signal: AbortSignal, picture: boolean, file?: File): Promise<Response> {
  if (!token) throw new Error('Sign in to access your profile.');
  const body = file ? new FormData() : undefined;
  if (file) body!.append('file', file);
  let response: Response;
  try {
    response = await fetch(endpoint(userId, picture), {
      method: file ? 'PUT' : 'GET', body,
      headers: { Authorization: 'Bearer ' + token, Accept: picture && !file ? 'image/png, image/jpeg' : 'application/json' },
      credentials: 'omit', redirect: 'error', cache: 'no-store',
      signal: AbortSignal.any([signal, AbortSignal.timeout(15000)]),
    });
  } catch {
    if (signal.aborted) throw new Error('Request cancelled.');
    throw new Error('The profile service could not be reached. Please try again.');
  }
  if (response.ok) return response;
  if (response.status === 404 && !file) return response;
  let code: unknown;
  try { code = (await response.json()).code; } catch { /* use safe status message */ }
  const messages: Record<string, string> = {
    invalid_image: 'Choose a valid, nonempty JPEG or PNG image.',
    unsupported_format: 'Only JPEG and PNG images are supported.',
    missing_file: 'Choose a picture to upload.',
    file_too_large: 'Image is larger than 2 MB.',
  };
  if ((response.status === 400 || response.status === 413) && typeof code === 'string' && messages[code])
    throw new Error(messages[code]);
  if (response.status === 401) throw new Error('Your session is no longer accepted. Please sign in again.');
  if (response.status === 403) throw new Error('You do not have permission to access this profile.');
  if (response.status === 503) throw new Error('Profile storage is unavailable. Please try again later.');
  throw new Error('The profile request failed. Please try again.');
}
function parseProfile(value: unknown, userId: string): Profile {
  if (!value || typeof value !== 'object') throw new Error('The profile service returned an unexpected response.');
  const p = value as Partial<Profile>;
  if (p.userId?.toLowerCase() !== userId.toLowerCase() || typeof p.hasPicture !== 'boolean'
      || typeof p.updatedAt !== 'string' || !Number.isFinite(Date.parse(p.updatedAt))
      || (p.hasPicture ? p.pictureUrl !== `/profiles/${p.userId}/picture`
          || !['image/png', 'image/jpeg'].includes(p.pictureContentType || '')
        : p.pictureUrl !== null || p.pictureContentType !== null))
    throw new Error('The profile service returned an unexpected response.');
  return p as Profile;
}
export async function getProfile(userId: string, token: string, signal: AbortSignal): Promise<Profile | null> {
  const response = await request(userId, token, signal, false);
  if (response.status === 404) return null;
  return readProfile(response, userId);
}
export async function uploadPicture(userId: string, token: string, file: File, signal: AbortSignal): Promise<Profile> {
  const response = await request(userId, token, signal, true, file);
  return readProfile(response, userId);
}
export async function getPicture(userId: string, token: string, signal: AbortSignal): Promise<Blob> {
  const response = await request(userId, token, signal, true);
  if (response.status === 404) throw new Error('Your picture was not found. Refresh your profile to try again.');
  const type = response.headers.get('Content-Type')?.split(';')[0].trim();
  if (type !== 'image/png' && type !== 'image/jpeg') throw new Error('The profile service returned an unsupported image.');
  const blob = await response.blob();
  if (blob.size === 0 || blob.size > maxPictureBytes) throw new Error('The profile service returned an invalid image size.');
  return blob;
}

async function readProfile(response: Response, userId: string): Promise<Profile> {
  try { return parseProfile(await response.json(), userId); }
  catch { throw new Error('The profile service returned an unexpected response.'); }
}
