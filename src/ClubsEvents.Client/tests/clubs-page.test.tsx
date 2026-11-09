import { act, render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import { ClubsPage } from '../src/features/ClubsPage';
import { ApiError } from '../src/api/client';
import type { Club } from '../src/api/types';
import { actor, apiFixture, club } from './fixtures';

async function loadClub() {
  await userEvent.type(screen.getByLabelText('Club ID', { exact: true }), club.id);
  await userEvent.click(screen.getByRole('button', { name: 'Load club' }));
  await screen.findByRole('heading', { name: club.name });
}

describe('Club workspace', () => {
  it('creates a club, assigns an organizer and reports independent eligibility flags', async () => {
    const api = apiFixture();
    vi.mocked(api.getEligibility).mockResolvedValue({ clubId: club.id, organizerId: actor.id, isActive: false, isOrganizer: true });
    render(<ClubsPage api={api} actor={actor} />);
    await userEvent.type(screen.getByLabelText('Club name'), '  Chess Club  ');
    await userEvent.click(screen.getByRole('button', { name: 'Create club' }));
    await screen.findByRole('heading', { name: club.name });
    expect(api.createClub).toHaveBeenCalledWith('Chess Club');
    await userEvent.type(screen.getByLabelText('Organizer ID', { exact: true }), actor.id);
    await userEvent.click(screen.getByRole('button', { name: 'Assign organizer' }));
    await waitFor(() => expect(api.assignOrganizer).toHaveBeenCalledWith(club.id, actor.id));
    await userEvent.click(screen.getByRole('button', { name: 'Check eligibility' }));
    await screen.findByText('Event access needs attention');
    expect(screen.getByText('Assigned', { selector: 'dd' })).toBeInTheDocument();
    expect(screen.getByText('Inactive', { selector: 'dd' })).toBeInTheDocument();
  });

  it.each(['student', 'organizer'] as const)('keeps %s club access read-only', async (role) => {
    const api = apiFixture();
    render(<ClubsPage api={api} actor={{ ...actor, role }} />);
    await loadClub();
    expect(screen.queryByRole('button', { name: 'Create club' })).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Assign organizer' })).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Deactivate club' })).not.toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Check eligibility' })).toBeEnabled();
  });

  it('preserves the server state when a status change fails', async () => {
    const api = apiFixture();
    vi.mocked(api.setClubStatus).mockRejectedValue(new ApiError(503, 'storage_unavailable', 'Please try again shortly.'));
    render(<ClubsPage api={api} actor={actor} />);
    await loadClub();
    await userEvent.click(screen.getByRole('button', { name: 'Deactivate club' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('Please try again shortly.');
    expect(screen.getByRole('button', { name: 'Deactivate club' })).toBeInTheDocument();
    expect(screen.queryByText('Club deactivated. Organizer assignments have been kept.')).not.toBeInTheDocument();
  });

  it('does not duplicate a pending create or claim success before the server responds', async () => {
    const api = apiFixture();
    let complete!: (value: Club) => void;
    vi.mocked(api.createClub).mockImplementation(() => new Promise((resolve) => { complete = resolve; }));
    render(<ClubsPage api={api} actor={actor} />);
    await userEvent.type(screen.getByLabelText('Club name'), 'Chess Club');
    await userEvent.dblClick(screen.getByRole('button', { name: 'Create club' }));
    expect(api.createClub).toHaveBeenCalledTimes(1);
    expect(screen.queryByRole('heading', { name: club.name })).not.toBeInTheDocument();
    await act(async () => complete({ ...club }));
    expect(await screen.findByRole('heading', { name: club.name })).toBeInTheDocument();
  });

  it('clears loaded records on identity changes and passes a selected club to event planning', async () => {
    const api = apiFixture(); const onUseClub = vi.fn();
    const view = render(<ClubsPage api={api} actor={actor} onUseClub={onUseClub} />);
    await loadClub();
    await userEvent.click(screen.getByRole('button', { name: 'Plan an event' }));
    expect(onUseClub).toHaveBeenCalledWith(club.id);
    view.rerender(<ClubsPage api={api} actor={{ ...actor, id: '44444444-4444-4444-8444-444444444444', role: 'student' }} onUseClub={onUseClub} />);
    await waitFor(() => expect(screen.queryByRole('heading', { name: club.name })).not.toBeInTheDocument());
  });
});
