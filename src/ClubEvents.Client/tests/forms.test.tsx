import { beforeEach, describe, expect, it, vi } from 'vitest';
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import RegistrationPage from '../src/features/registration/RegistrationPage';
import AttendancePage from '../src/features/attendance/AttendancePage';

const auth = vi.hoisted(() => ({ session: { access_token: 'test-access-token' } as { access_token: string } | null }));
vi.mock('../src/auth/AuthProvider', () => ({ useAuth: () => auth }));
vi.mock('../src/components/ServiceStatus', () => ({ default: () => null }));

function json(body: object, status = 200) {
  return { ok: status >= 200 && status < 300, json: async () => body } as Response;
}

beforeEach(() => {
  cleanup();
  auth.session = { access_token: 'test-access-token' };
  vi.stubGlobal('fetch', vi.fn());
});

describe('Registration forms', () => {
  it('disables protected actions when signed out', () => {
    auth.session = null;
    render(<RegistrationPage />);
    for (const name of ['Save registration settings', 'Register', 'Cancel registration'])
      expect((screen.getByRole('button', { name }) as HTMLButtonElement).disabled).toBe(true);
    expect(globalThis.fetch).not.toHaveBeenCalled();
  });

  it('submits setup with bearer auth and shows remaining capacity', async () => {
    const fetch = vi.mocked(globalThis.fetch);
    fetch.mockResolvedValue(json({ eventId: 'event-1', remainingCapacity: 3 }, 201));
    render(<RegistrationPage />);
    const fields = screen.getAllByRole('textbox', { name: 'Event ID' });
    fireEvent.change(fields[0], { target: { value: 'event-1' } });
    fireEvent.change(screen.getByLabelText('Opens at'), { target: { value: '2026-11-05T10:00' } });
    fireEvent.change(screen.getByLabelText('Closes at'), { target: { value: '2026-11-05T11:00' } });
    await userEvent.click(screen.getByRole('button', { name: 'Save registration settings' }));
    await screen.findByText(/3 places are available/);
    expect(fetch).toHaveBeenCalledOnce();
    const [url, init] = fetch.mock.calls[0];
    expect(String(url)).toContain('/registration-events');
    expect((init?.headers as Record<string, string>).Authorization).toBe('Bearer test-access-token');
    expect(JSON.parse(String(init?.body))).toMatchObject({ eventId: 'event-1', capacity: 30 });
  });

  it('shows a dependency failure without reporting setup success', async () => {
    vi.mocked(globalThis.fetch).mockResolvedValue(json({ title: 'Event Planning is unavailable.' }, 503));
    render(<RegistrationPage />);
    fireEvent.change(screen.getAllByRole('textbox', { name: 'Event ID' })[0], { target: { value: 'event-1' } });
    fireEvent.change(screen.getByLabelText('Opens at'), { target: { value: '2026-11-05T10:00' } });
    fireEvent.change(screen.getByLabelText('Closes at'), { target: { value: '2026-11-05T11:00' } });
    await userEvent.click(screen.getByRole('button', { name: 'Save registration settings' }));
    expect(await screen.findByRole('alert')).toHaveProperty('textContent', 'Event Planning is unavailable.');
    expect(screen.queryByText(/places are available/)).toBeNull();
  });

  it('registers then cancels using the returned registration ID', async () => {
    const fetch = vi.mocked(globalThis.fetch);
    fetch.mockResolvedValueOnce(json({ id: 'registration-1', eventId: 'event-1', status: 'active' }, 201));
    fetch.mockResolvedValueOnce(json({ id: 'registration-1', eventId: 'event-1', status: 'cancelled' }));
    render(<RegistrationPage />);
    fireEvent.change(screen.getAllByRole('textbox', { name: 'Event ID' })[1], { target: { value: 'event-1' } });
    await userEvent.click(screen.getByRole('button', { name: 'Register' }));
    await screen.findByText(/Registration registration-1: active/);
    expect((screen.getByRole('textbox', { name: 'Registration ID' }) as HTMLInputElement).value).toBe('registration-1');
    await userEvent.click(screen.getByRole('button', { name: 'Cancel registration' }));
    await screen.findByText(/Registration registration-1: cancelled/);
    expect(String(fetch.mock.calls[1][0])).toContain('/registrations/registration-1/cancel');
  });
});

describe('Attendance forms', () => {
  it('disables protected actions when signed out', () => {
    auth.session = null;
    render(<AttendancePage />);
    for (const name of ['Open session', 'Check in', 'Close session'])
      expect((screen.getByRole('button', { name }) as HTMLButtonElement).disabled).toBe(true);
    expect(globalThis.fetch).not.toHaveBeenCalled();
  });

  it('opens a session, checks in, and closes it over authenticated HTTP', async () => {
    const fetch = vi.mocked(globalThis.fetch);
    fetch.mockResolvedValueOnce(json({ eventId: 'event-1', status: 'open' }, 201));
    fetch.mockResolvedValueOnce(json({ id: 'checkin-1', registrationId: 'registration-1' }, 201));
    fetch.mockResolvedValueOnce(json({ eventId: 'event-1', status: 'closed' }));
    render(<AttendancePage />);
    fireEvent.change(screen.getByRole('textbox', { name: 'Event ID' }), { target: { value: 'event-1' } });
    await userEvent.click(screen.getByRole('button', { name: 'Open session' }));
    await screen.findByText(/Session for event-1 is open/);
    fireEvent.change(screen.getByRole('textbox', { name: 'Registration ID' }), { target: { value: 'registration-1' } });
    await userEvent.click(screen.getByRole('button', { name: 'Check in' }));
    await screen.findByText(/Check-in checkin-1 recorded/);
    expect(JSON.parse(String(fetch.mock.calls[1][1]?.body))).toEqual({ registrationId: 'registration-1' });
    await userEvent.click(screen.getByRole('button', { name: 'Close session' }));
    await screen.findByText(/Session for event-1 is closed/);
    expect(fetch.mock.calls.every(([, init]) =>
      (init?.headers as Record<string, string>).Authorization === 'Bearer test-access-token')).toBe(true);
  });

  it('shows check-in errors without claiming a recorded check-in', async () => {
    vi.mocked(globalThis.fetch).mockResolvedValue(json({ title: 'Registration is not eligible.' }, 409));
    render(<AttendancePage />);
    fireEvent.change(screen.getByRole('textbox', { name: 'Event ID' }), { target: { value: 'event-1' } });
    fireEvent.change(screen.getByRole('textbox', { name: 'Registration ID' }), { target: { value: 'registration-1' } });
    await userEvent.click(screen.getByRole('button', { name: 'Check in' }));
    await waitFor(() => expect(screen.getByRole('alert').textContent).toBe('Registration is not eligible.'));
    expect(screen.queryByText(/recorded/)).toBeNull();
  });
});
