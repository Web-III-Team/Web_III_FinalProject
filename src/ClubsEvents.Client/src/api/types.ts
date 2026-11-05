export type Role = 'student' | 'organizer' | 'staff';
export interface Actor { id: string; email: string; role: Role | null }
export interface Club { id: string; name: string; isActive: boolean }
export interface OrganizerAssignment { clubId: string; organizerId: string }
export interface Eligibility extends OrganizerAssignment { isActive: boolean; isOrganizer: boolean }
export type EventStatus = 'draft' | 'published' | 'cancelled';
export interface EventRecord {
  id: string; clubId: string; organizerId: string; title: string; description: string | null;
  startsAt: string; endsAt: string; status: EventStatus; version: number;
}
export interface EventContent { title: string; description: string | null; startsAt: string; endsAt: string }
export interface CreateEvent extends EventContent { clubId: string; organizerId: string }
export interface UpdateEvent extends EventContent { version: number }
export interface WorkspaceApi {
  getClub(id: string): Promise<Club>;
  createClub(name: string): Promise<Club>;
  assignOrganizer(clubId: string, organizerId: string): Promise<OrganizerAssignment>;
  setClubStatus(clubId: string, isActive: boolean): Promise<Club>;
  getEligibility(clubId: string, organizerId: string): Promise<Eligibility>;
  getEvent(id: string): Promise<EventRecord>;
  createEvent(input: CreateEvent): Promise<EventRecord>;
  updateEvent(id: string, input: UpdateEvent): Promise<EventRecord>;
  publishEvent(id: string, version: number): Promise<EventRecord>;
  cancelEvent(id: string, version: number): Promise<EventRecord>;
}

export function isUuid(value: string): boolean {
  return /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(value) && !/^0{8}-0{4}-0{4}-0{4}-0{12}$/.test(value);
}
