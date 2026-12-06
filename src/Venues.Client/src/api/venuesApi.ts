import { getAccessToken } from './supabaseClient';
import { serviceUrl } from '../config';

// Read at call time: production uses /runtime-config.js; standalone development defaults to Venues.Api's http port.
const baseUrl = () => serviceUrl('VITE_VENUES_API_URL', 'http://localhost:5003');

export interface Room {
  id: string;
  name: string;
  building: string;
  capacity: number;
}

export interface Booking {
  id: string;
  roomId: string;
  eventId: string;
  startsAt: string;
  endsAt: string;
  expectedAttendees: number;
  status: string;
  createdAt: string;
}

export interface CreateBookingRequest {
  roomId: string;
  eventId: string;
  startsAt: string;
  endsAt: string;
  expectedAttendees: number;
}

async function authHeaders(): Promise<HeadersInit> {
  const token = await getAccessToken();
  return {
    'Content-Type': 'application/json',
    ...(token ? { Authorization: `Bearer ${token}` } : {}),
  };
}

export async function listRooms(): Promise<Room[]> {
  const res = await fetch(`${baseUrl()}/rooms`, { headers: await authHeaders() });
  if (!res.ok) throw new Error(`Failed to load rooms: ${res.status}`);
  return res.json();
}

export async function createBooking(req: CreateBookingRequest): Promise<Booking> {
  const res = await fetch(`${baseUrl()}/venue-bookings`, {
    method: 'POST',
    headers: await authHeaders(),
    body: JSON.stringify(req),
  });
  if (!res.ok) {
    const err = await res.json().catch(() => ({}));
    throw new Error(err.title ?? `Failed to create booking: ${res.status}`);
  }
  return res.json();
}

export async function getBooking(id: string): Promise<Booking> {
  const res = await fetch(`${baseUrl()}/venue-bookings/${id}`, { headers: await authHeaders() });
  if (res.status === 404) throw new Error('Booking not found');
  if (!res.ok) throw new Error(`Failed to load booking: ${res.status}`);
  return res.json();
}

export async function cancelBooking(id: string): Promise<void> {
  const res = await fetch(`${baseUrl()}/venue-bookings/${id}/cancel`, {
    method: 'POST',
    headers: await authHeaders(),
  });
  if (!res.ok) {
    const err = await res.json().catch(() => ({}));
    throw new Error(err.title ?? `Failed to cancel booking: ${res.status}`);
  }
}
