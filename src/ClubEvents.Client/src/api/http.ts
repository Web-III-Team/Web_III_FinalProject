export type ServiceName = 'Registration' | 'Attendance';
export type HealthResponse = { service: ServiceName; status: 'ok' };
export type AccessResponse = { subject: string; permissions: string[] };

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

export async function getAccess(service: ServiceName, token: string, signal: AbortSignal): Promise<AccessResponse> {
  const url = new URL(urls[service].replace(/\/$/, '') + '/access');
  if (url.protocol !== 'https:' && !(url.protocol === 'http:' && url.hostname === 'localhost')) {
    throw new Error('The service needs a secure connection before sign-in can be used.');
  }
  let response: Response;
  try {
    response = await fetch(url, {
      signal: AbortSignal.any([signal, AbortSignal.timeout(10000)]),
      credentials: 'omit',
      redirect: 'error',
      headers: { Accept: 'application/json', Authorization: 'Bearer ' + token },
    });
  } catch {
    throw new Error('The service could not be reached. Please check the connection and try again.');
  }
  if (response.status === 401) throw new Error('Sign in again, or check that the service identity provider is configured.');
  if (response.status === 403) throw new Error('Your account does not have permission to use this service.');
  if (!response.ok) throw new Error('Your permissions could not be checked. Please try again.');
  const body: unknown = await response.json();
  if (!body || typeof body !== 'object' || !('subject' in body) || typeof body.subject !== 'string'
      || !('permissions' in body) || !Array.isArray(body.permissions)
      || !body.permissions.every(permission => typeof permission === 'string')) {
    throw new Error('The service returned an unexpected access response.');
  }
  return { subject: body.subject, permissions: body.permissions };
}
