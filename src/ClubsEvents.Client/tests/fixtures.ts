import { vi } from 'vitest';
import type { Actor, Club, EventRecord, WorkspaceApi } from '../src/api/types';

export const actor: Actor = { id: '11111111-1111-4111-8111-111111111111', email: 'felipe@example.test', role: 'staff' };
export const club: Club = { id: '22222222-2222-4222-8222-222222222222', name: 'Chess Club', isActive: true };
export const event: EventRecord = {
  id: '33333333-3333-4333-8333-333333333333', clubId: club.id, organizerId: actor.id,
  title: 'Chess workshop', description: 'An introductory workshop.',
  startsAt: '2026-12-01T17:00:00Z', endsAt: '2026-12-01T18:00:00Z', status: 'draft', version: 1,
};

export function apiFixture(): WorkspaceApi {
  return {
    getClub: vi.fn().mockResolvedValue({ ...club }), createClub: vi.fn().mockResolvedValue({ ...club }),
    assignOrganizer: vi.fn().mockResolvedValue({ clubId: club.id, organizerId: actor.id }),
    setClubStatus: vi.fn().mockResolvedValue({ ...club, isActive: false }),
    getEligibility: vi.fn().mockResolvedValue({ clubId: club.id, organizerId: actor.id, isActive: true, isOrganizer: true }),
    getEvent: vi.fn().mockResolvedValue({ ...event }), createEvent: vi.fn().mockResolvedValue({ ...event }),
    updateEvent: vi.fn().mockResolvedValue({ ...event, title: 'Updated workshop', version: 2 }),
    publishEvent: vi.fn().mockResolvedValue({ ...event, status: 'published', version: 2 }),
    cancelEvent: vi.fn().mockResolvedValue({ ...event, status: 'cancelled', version: 3 }),
  };
}
