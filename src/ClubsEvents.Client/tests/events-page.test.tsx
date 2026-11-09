import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import { EventsPage } from '../src/features/EventsPage';
import { ApiError } from '../src/api/client';
import { actor, apiFixture, club, event } from './fixtures';

async function loadEvent() {
  await userEvent.type(screen.getByLabelText('Event ID'), event.id);
  await userEvent.click(screen.getByRole('button', { name: 'Find event' }));
  await screen.findByRole('heading', { name: event.title });
}

describe('Event workspace', () => {
  it('uses the signed-in owner and converts local create inputs into UTC instants', async () => {
    const api = apiFixture();
    render(<EventsPage api={api} actor={actor} initialClubId={club.id} />);
    expect(screen.getByLabelText('Organizer ID', { exact: true })).toHaveValue(actor.id);
    expect(screen.getByLabelText('Organizer ID', { exact: true })).toHaveAttribute('readonly');
    await userEvent.type(screen.getByLabelText('Event title', { exact: true }), event.title);
    fireEvent.change(screen.getByLabelText('Starts at (local time)', { exact: true }), { target: { value: '2026-12-01T12:00' } });
    fireEvent.change(screen.getByLabelText('Ends at (local time)', { exact: true }), { target: { value: '2026-12-01T13:00' } });
    await userEvent.click(screen.getByRole('button', { name: 'Create draft' }));
    await waitFor(() => expect(api.createEvent).toHaveBeenCalledWith({ clubId: club.id, organizerId: actor.id,
      title: event.title, description: null,
      startsAt: new Date('2026-12-01T12:00').toISOString(), endsAt: new Date('2026-12-01T13:00').toISOString() }));
    expect(await screen.findByText('Draft created. Review its details before publishing.')).toBeInTheDocument();
  });

  it('uses server revisions for edits, publication and cancellation', async () => {
    const api = apiFixture();
    vi.mocked(api.publishEvent).mockResolvedValue({ ...event, status: 'published', version: 3 });
    vi.mocked(api.cancelEvent).mockResolvedValue({ ...event, status: 'cancelled', version: 4 });
    render(<EventsPage api={api} actor={actor} />);
    await loadEvent();
    const edit = screen.getByLabelText(/edit event title/i);
    await userEvent.clear(edit); await userEvent.type(edit, 'Updated workshop');
    expect(screen.getByRole('button', { name: 'Publish event' })).toBeDisabled();
    await userEvent.click(screen.getByRole('button', { name: 'Save changes' }));
    await waitFor(() => expect(api.updateEvent).toHaveBeenCalledWith(event.id, expect.objectContaining({ title: 'Updated workshop', version: 1 })));
    await screen.findByText('Draft changes saved.');
    await userEvent.click(screen.getByRole('button', { name: 'Publish event' }));
    await waitFor(() => expect(api.publishEvent).toHaveBeenCalledWith(event.id, 2));
    await screen.findByText('Event published. It is ready for registration setup.');
    await userEvent.click(screen.getByRole('button', { name: 'Cancel event' }));
    await waitFor(() => expect(api.cancelEvent).toHaveBeenCalledWith(event.id, 3));
    await screen.findByText(/Event cancelled\. Room bookings/);
    expect(screen.queryByRole('button', { name: 'Publish event' })).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Cancel event' })).not.toBeInTheDocument();
  });

  it('preserves unsaved input after a conflict and requires explicit reload before another action', async () => {
    const api = apiFixture();
    vi.mocked(api.updateEvent).mockRejectedValue(new ApiError(409, 'event_conflict', 'This event changed. Reload it before trying again.'));
    render(<EventsPage api={api} actor={actor} />);
    await loadEvent();
    const edit = screen.getByLabelText(/edit event title/i);
    await userEvent.clear(edit); await userEvent.type(edit, 'Unsaved edit');
    await userEvent.click(screen.getByRole('button', { name: 'Save changes' }));
    expect(await screen.findByRole('alert')).toHaveTextContent(/reload/i);
    expect(edit).toHaveValue('Unsaved edit');
    expect(screen.getByRole('button', { name: 'Save changes' })).toBeDisabled();
    expect(screen.getByRole('button', { name: 'Publish event' })).toBeDisabled();
    expect(screen.queryByText('Draft changes saved.')).not.toBeInTheDocument();
    vi.mocked(api.getEvent).mockResolvedValue({ ...event, title: 'Server edit', version: 2 });
    await userEvent.click(screen.getByRole('button', { name: 'Reload event' }));
    await screen.findByText('Latest event details loaded.');
    expect(screen.getByLabelText(/edit event title/i)).toHaveValue('Server edit');
  });

  it('keeps conflict protection after a failed reload and unrelated local validation failure', async () => {
    const api = apiFixture();
    vi.mocked(api.publishEvent).mockRejectedValue(new ApiError(409, 'event_conflict', 'This event changed. Reload it before trying again.'));
    render(<EventsPage api={api} actor={actor} initialClubId={club.id} />);
    await loadEvent();
    await userEvent.click(screen.getByRole('button', { name: 'Publish event' }));
    expect(await screen.findByRole('alert')).toHaveTextContent(/reload/i);
    vi.mocked(api.getEvent).mockRejectedValue(new ApiError(503, 'storage_unavailable', 'The service is unavailable.'));
    await userEvent.click(screen.getByRole('button', { name: 'Reload event' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('The service is unavailable.');
    expect(screen.getByRole('button', { name: 'Reload event' })).toBeEnabled();
    expect(screen.getByRole('button', { name: 'Publish event' })).toBeDisabled();
    expect(screen.getByRole('button', { name: 'Cancel event' })).toBeDisabled();

    // A different form's local error must not make the stale record actionable again.
    const createClub = screen.getByLabelText('Club ID', { exact: true });
    await userEvent.clear(createClub); await userEvent.type(createClub, 'invalid-club');
    await userEvent.type(screen.getByLabelText('Event title', { exact: true }), 'Another draft');
    fireEvent.change(screen.getByLabelText('Starts at (local time)', { exact: true }), { target: { value: '2026-12-01T12:00' } });
    fireEvent.change(screen.getByLabelText('Ends at (local time)', { exact: true }), { target: { value: '2026-12-01T13:00' } });
    await userEvent.click(screen.getByRole('button', { name: 'Create draft' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('Enter a valid club ID.');
    expect(api.createEvent).not.toHaveBeenCalled();
    expect(screen.getByRole('button', { name: 'Reload event' })).toBeEnabled();
    expect(screen.getByRole('button', { name: 'Publish event' })).toBeDisabled();
    expect(screen.getByRole('button', { name: 'Cancel event' })).toBeDisabled();
    const editForm = screen.getByLabelText(/edit event title/i).closest('form');
    expect(editForm).not.toBeNull();
    fireEvent.submit(editForm!);
    expect(api.updateEvent).not.toHaveBeenCalled();
  });

  it('keeps another organizer’s draft read-only even for staff', async () => {
    const api = apiFixture();
    vi.mocked(api.getEvent).mockResolvedValue({ ...event, organizerId: '44444444-4444-4444-8444-444444444444' });
    render(<EventsPage api={api} actor={actor} />);
    await loadEvent();
    expect(screen.getByText(/Only this event’s organizer can make changes/)).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Save changes' })).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Publish event' })).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Cancel event' })).not.toBeInTheDocument();
  });

  it('does not expose creation or lifecycle controls to students', async () => {
    const api = apiFixture();
    vi.mocked(api.getEvent).mockResolvedValue({ ...event, status: 'published' });
    render(<EventsPage api={api} actor={{ ...actor, role: 'student' }} />);
    await loadEvent();
    expect(screen.queryByRole('button', { name: 'Create draft' })).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Publish event' })).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Cancel event' })).not.toBeInTheDocument();
  });
});
