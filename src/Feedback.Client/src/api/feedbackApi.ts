import { getAccessToken } from './supabaseClient';

const BASE_URL = import.meta.env.VITE_FEEDBACK_API_URL as string;

export interface FeedbackSubmission {
  id: string;
  eventId: string;
  attendanceId: string;
  rating: number;
  comment?: string;
  submittedAt: string;
}

export interface FeedbackSummary {
  eventId: string;
  responseCount: number;
  averageRating: number | null;
  ratingCounts: Record<string, number>;
}

async function authHeaders(): Promise<HeadersInit> {
  const token = await getAccessToken();
  return {
    'Content-Type': 'application/json',
    ...(token ? { Authorization: `Bearer ${token}` } : {}),
  };
}

export async function submitFeedback(
  eventId: string, attendanceId: string, rating: number, comment?: string
): Promise<FeedbackSubmission> {
  const res = await fetch(`${BASE_URL}/feedback`, {
    method: 'POST',
    headers: await authHeaders(),
    body: JSON.stringify({ eventId, attendanceId, rating, comment }),
  });
  if (!res.ok) {
    const err = await res.json().catch(() => ({}));
    throw new Error(err.title ?? `Failed to submit feedback: ${res.status}`);
  }
  return res.json();
}

export async function getEventSummary(eventId: string): Promise<FeedbackSummary> {
  const res = await fetch(`${BASE_URL}/events/${eventId}/feedback-summary`);
  if (!res.ok) throw new Error(`Failed to load summary: ${res.status}`);
  return res.json();
}
