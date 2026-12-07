import { isUuid, type Club, type Eligibility, type EventRecord, type OrganizerAssignment, type WorkspaceApi } from './types';
import { setting } from '../config';

export class ApiError extends Error {
  constructor(public readonly status: number, public readonly code: string, message: string) { super(message); this.name = 'ApiError'; }
}

const messages: Record<string, string> = {
  invalid_club_name: 'Enter a club name of 1–100 characters.', duplicate_club_name: 'A club with this name already exists.',
  invalid_club_id: 'Enter a valid club ID.', invalid_organizer_id: 'Enter a valid organizer ID.',
  club_not_found: 'This club could not be found.', duplicate_organizer: 'This organizer is already assigned to the club.',
  invalid_club_status: 'Choose whether the club is active.', invalid_event: 'Check the title, description, and event times.',
  invalid_event_id: 'Enter a valid event ID.', event_not_found: 'This event could not be found.',
  invalid_event_version: 'Reload this event before making changes.', event_conflict: 'This event changed. Reload it before trying again.',
  event_not_draft: 'This event is no longer a draft. Reload it to see its current status.',
  event_forbidden: 'You do not have permission to access or change this event.',
  invalid_actor_identity: 'Your account is not ready to manage events. Contact your team administrator.',
  club_inactive: 'This club is inactive. It must be active before creating or publishing an event.',
  organizer_not_assigned: 'You must be assigned as an organizer of this club.',
  dependency_unavailable: 'Club eligibility could not be checked. Please try again shortly.',
  storage_unavailable: 'This service cannot reach its records right now. Please try again shortly.',
};

export function errorMessage(error: unknown): string {
  return error instanceof ApiError ? error.message : 'Something went wrong. Please try again.';
}

function record(value: unknown): Record<string, unknown> {
  if (!value || typeof value !== 'object' || Array.isArray(value)) throw new Error('Invalid response');
  return value as Record<string, unknown>;
}
function uuid(value: unknown): boolean { return typeof value === 'string' && isUuid(value); }
function club(value: unknown): Club {
  const item = record(value);
  if (!uuid(item.id) || typeof item.name !== 'string' || typeof item.isActive !== 'boolean') throw new Error('Invalid club');
  return item as unknown as Club;
}
function assignment(value: unknown): OrganizerAssignment {
  const item = record(value);
  if (!uuid(item.clubId) || !uuid(item.organizerId)) throw new Error('Invalid assignment');
  return item as unknown as OrganizerAssignment;
}
function eligibility(value: unknown): Eligibility {
  const item = record(value); assignment(value);
  if (typeof item.isActive !== 'boolean' || typeof item.isOrganizer !== 'boolean') throw new Error('Invalid eligibility');
  return item as unknown as Eligibility;
}
function event(value: unknown): EventRecord {
  const item = record(value);
  if (!uuid(item.id) || !uuid(item.clubId) || !uuid(item.organizerId) || typeof item.title !== 'string' ||
      !(item.description === null || typeof item.description === 'string') ||
      typeof item.startsAt !== 'string' || !Number.isFinite(Date.parse(item.startsAt)) ||
      typeof item.endsAt !== 'string' || !Number.isFinite(Date.parse(item.endsAt)) ||
      typeof item.status !== 'string' || !['draft', 'published', 'cancelled'].includes(item.status) ||
      typeof item.version !== 'number' || !Number.isSafeInteger(item.version) || item.version < 1) throw new Error('Invalid event');
  return item as unknown as EventRecord;
}

function apiBase(value: string): string {
  if (value.startsWith('/') && !value.startsWith('//') && !value.includes('\\') && !/[?#]/.test(value)) return value.replace(/\/$/, '');
  const url = new URL(value);
  const loopback = ['localhost', '127.0.0.1', '[::1]'].includes(url.hostname);
  if (url.username || url.password || url.search || url.hash ||
      (url.protocol !== 'https:' && !(import.meta.env.DEV && url.protocol === 'http:' && loopback)))
    throw new Error('API URL must use HTTPS or a same-origin path.');
  return url.href.replace(/\/$/, '');
}

/**
 * Where the Clubs and Events APIs live. Development keeps the Vite proxy paths (/api/clubs, /api/events) unless a URL
 * is set; production uses the absolute HTTPS URLs from /runtime-config.js and fails if they are missing, so a deployed
 * client never silently calls a same-origin path that doesn't exist.
 */
export function defaultApiBases(): { clubs: string; events: string } {
  const clubs = setting('VITE_CLUBS_API_URL');
  const events = setting('VITE_EVENTS_API_URL');
  if (import.meta.env.DEV) return { clubs: clubs || '/api/clubs', events: events || '/api/events' };
  if (!clubs || !events) throw new Error('The Clubs and Events service addresses are not configured.');
  return { clubs, events };
}

export function createWorkspaceApi(getAccessToken: () => Promise<string | null>,
  bases = defaultApiBases()): WorkspaceApi {
  const urls = { clubs: apiBase(bases.clubs), events: apiBase(bases.events) };
  async function request<T>(parse: (value: unknown) => T, service: keyof typeof urls, path: string, method = 'GET', body?: unknown): Promise<T> {
    const token = await getAccessToken();
    if (!token) throw new ApiError(401, 'sign_in_required', 'Sign in again to continue.');
    let response: Response;
    try {
      response = await fetch(urls[service] + path, {
        method, redirect: 'error', credentials: 'omit',
        headers: { Authorization: `Bearer ${token}`, ...(body === undefined ? {} : { 'Content-Type': 'application/json' }) },
        ...(body === undefined ? {} : { body: JSON.stringify(body) }),
      });
    } catch { throw new ApiError(0, 'network_error', 'The service could not be reached. Check your connection and try again.'); }
    if (!response.ok) {
      let code = '';
      try { const error = await response.json(); if (typeof error.code === 'string') code = error.code; } catch { /* Framework errors need no custom JSON. */ }
      const message = messages[code] || (response.status === 401 ? 'Your session has expired. Sign in again.'
        : response.status === 403 ? 'You do not have permission for this action.'
        : response.status === 404 ? 'This record could not be found.'
        : response.status === 409 ? 'This record changed. Reload it before trying again.'
        : response.status >= 500 ? 'The service is unavailable. Please try again shortly.' : 'Check the form and try again.');
      throw new ApiError(response.status, code, message);
    }
    try { return parse(await response.json()); }
    catch { throw new ApiError(502, 'invalid_response', 'The service returned an unexpected response. Please try again.'); }
  }
  const id = (value: string) => encodeURIComponent(value.trim());
  return {
    getClub: (value) => request(club, 'clubs', `/clubs/${id(value)}`),
    createClub: (name) => request(club, 'clubs', '/clubs', 'POST', { name }),
    assignOrganizer: (clubId, organizer) => request(assignment, 'clubs', `/clubs/${id(clubId)}/organizers`, 'POST', { organizerId: organizer.trim() }),
    setClubStatus: (clubId, isActive) => request(club, 'clubs', `/clubs/${id(clubId)}/status`, 'PATCH', { isActive }),
    getEligibility: (clubId, organizer) => request(eligibility, 'clubs', `/clubs/${id(clubId)}/organizers/${id(organizer)}/eligibility`),
    getEvent: (value) => request(event, 'events', `/events/${id(value)}`),
    createEvent: (input) => request(event, 'events', '/events', 'POST', input),
    updateEvent: (value, input) => request(event, 'events', `/events/${id(value)}`, 'PUT', input),
    publishEvent: (value, version) => request(event, 'events', `/events/${id(value)}/publish`, 'POST', { version }),
    cancelEvent: (value, version) => request(event, 'events', `/events/${id(value)}/cancel`, 'POST', { version }),
  };
}
