import { afterEach, describe, expect, it, vi } from 'vitest';
import { ApiError, createWorkspaceApi } from '../src/api/client';
import { actor, club, event } from './fixtures';

afterEach(() => vi.unstubAllGlobals());

function response(body: unknown, status = 200): Response {
  return new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } });
}

describe('REST client boundaries', () => {
  it('uses each public route and body, obtains a fresh token per operation, and rejects redirects', async () => {
    const token = vi.fn().mockResolvedValueOnce('first-session').mockResolvedValue('refreshed-session');
    const fetcher = vi.fn(async (path: string, _options?: RequestInit) => response(path.startsWith('/api/events') ? event
      : path.endsWith('/eligibility') ? { clubId: club.id, organizerId: actor.id, isActive: true, isOrganizer: true }
      : path.endsWith('/organizers') ? { clubId: club.id, organizerId: actor.id } : club));
    vi.stubGlobal('fetch', fetcher);
    const api = createWorkspaceApi(token, { clubs: '/api/clubs', events: '/api/events' });
    await api.getClub(club.id);
    await api.createClub('Chess Club');
    await api.assignOrganizer(club.id, ` ${actor.id} `);
    await api.setClubStatus(club.id, false);
    await api.getEligibility(club.id, actor.id);
    await api.getEvent(event.id);
    const content = { title: event.title, description: event.description, startsAt: event.startsAt, endsAt: event.endsAt };
    await api.createEvent({ ...content, clubId: club.id, organizerId: actor.id });
    await api.updateEvent(event.id, { ...content, version: 1 });
    await api.publishEvent(event.id, 2);
    await api.cancelEvent(event.id, 3);
    expect(token).toHaveBeenCalledTimes(10);
    const expected = [
      [`/api/clubs/clubs/${club.id}`, 'GET', undefined],
      ['/api/clubs/clubs', 'POST', { name: 'Chess Club' }],
      [`/api/clubs/clubs/${club.id}/organizers`, 'POST', { organizerId: actor.id }],
      [`/api/clubs/clubs/${club.id}/status`, 'PATCH', { isActive: false }],
      [`/api/clubs/clubs/${club.id}/organizers/${actor.id}/eligibility`, 'GET', undefined],
      [`/api/events/events/${event.id}`, 'GET', undefined],
      ['/api/events/events', 'POST', { ...content, clubId: club.id, organizerId: actor.id }],
      [`/api/events/events/${event.id}`, 'PUT', { ...content, version: 1 }],
      [`/api/events/events/${event.id}/publish`, 'POST', { version: 2 }],
      [`/api/events/events/${event.id}/cancel`, 'POST', { version: 3 }],
    ];
    expected.forEach(([path, method, body], index) => {
      const [actualPath, rawOptions] = fetcher.mock.calls[index];
      const options = rawOptions as RequestInit & { headers: Record<string, string> };
      expect(actualPath).toBe(path);
      expect(options).toMatchObject({ method, redirect: 'error', credentials: 'omit' });
      expect(options.headers.Authorization).toBe(`Bearer ${index === 0 ? 'first-session' : 'refreshed-session'}`);
      expect(options.body === undefined ? undefined : JSON.parse(String(options.body))).toEqual(body);
    });
  });

  it.each([
    [401, '', /session.*expired|sign in/i], [403, '', /permission/i],
    [409, 'event_conflict', /reload/i], [503, 'storage_unavailable', /cannot reach.*records/i],
    [503, 'dependency_unavailable', /eligibility could not be checked/i],
  ] as const)('reports %s errors without treating them as successful records', async (status, code, message) => {
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(response({ status, code, title: 'private server diagnostic' }, status)));
    const api = createWorkspaceApi(async () => 'token');
    const failure = await api.getEvent(event.id).catch((error: unknown) => error);
    expect(failure).toBeInstanceOf(ApiError);
    expect(failure).toMatchObject({ status, code });
    expect((failure as ApiError).message).toMatch(message);
    expect((failure as ApiError).message).not.toContain('private server diagnostic');
  });

  it('does not send protected requests when the session is missing', async () => {
    const fetcher = vi.fn(); vi.stubGlobal('fetch', fetcher);
    await expect(createWorkspaceApi(async () => null).createClub('Chess')).rejects.toMatchObject({ status: 401 });
    expect(fetcher).not.toHaveBeenCalled();
  });

  it('maps network failures and non-JSON successes to failures without sample fallbacks', async () => {
    const fetcher = vi.fn().mockRejectedValueOnce(new TypeError('offline')).mockResolvedValueOnce(new Response('<html>proxy error</html>'));
    vi.stubGlobal('fetch', fetcher);
    const api = createWorkspaceApi(async () => 'token');
    await expect(api.getClub(club.id)).rejects.toMatchObject({ status: 0, code: 'network_error' });
    await expect(api.getClub(club.id)).rejects.toMatchObject({ status: 502, code: 'invalid_response' });
  });

  it('rejects JSON that is not the expected public DTO', async () => {
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(response({ status: 'ready' })));
    await expect(createWorkspaceApi(async () => 'token').getEvent(event.id)).rejects.toMatchObject({ status: 502, code: 'invalid_response' });
  });

  it.each(['http://outside.example.test', 'https://user:password@example.test', 'https://example.test?key=secret', '//outside.example.test', '/api/clubs?token=bad'])('rejects unsafe API configuration %s', (base) => {
    expect(() => createWorkspaceApi(async () => 'token', { clubs: base, events: '/api/events' })).toThrow();
  });
});
