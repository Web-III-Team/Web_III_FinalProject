export type ServiceName = 'Registration' | 'Attendance';
export type HealthResponse = { service: ServiceName; status: 'ok' };

const urls: Record<ServiceName, string> = {
  Registration: import.meta.env.VITE_REGISTRATION_API_URL || 'http://localhost:5104',
  Attendance: import.meta.env.VITE_ATTENDANCE_API_URL || 'http://localhost:5105',
};

export async function getHealth(service: ServiceName, signal: AbortSignal): Promise<HealthResponse> {
  const response = await fetch(urls[service].replace(/\/$/, '') + '/health', {
    signal,
    headers: { Accept: 'application/json' },
    credentials: 'omit',
  });
  if (!response.ok) throw new Error('The service returned an error (' + response.status + ').');
  const body: unknown = await response.json();
  if (!body || typeof body !== 'object' || !('service' in body) || !('status' in body)
      || body.service !== service || body.status !== 'ok') {
    throw new Error('The service returned an unexpected response.');
  }
  return { service, status: 'ok' };
}
