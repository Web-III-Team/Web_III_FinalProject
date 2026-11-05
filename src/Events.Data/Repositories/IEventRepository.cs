using Events.Domain.Entities;

namespace Events.Data.Repositories;

/// <summary>Persistence operations within Event Planning's boundary.</summary>
public interface IEventRepository
{
    /// <summary>Reads an untracked event, or null if not found.</summary>
    Task<PlannedEvent?> GetAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Persists a new event without changing its identity or ownership.</summary>
    Task AddAsync(PlannedEvent item, CancellationToken cancellationToken);

    /// <summary>Atomically saves one draft edit if ownership, state and revision still match.</summary>
    Task<bool> TryUpdateDraftAsync(PlannedEvent updated, long expectedVersion, CancellationToken cancellationToken);

    /// <summary>Atomically changes only lifecycle state and revision if ownership, prior state and revision match.</summary>
    Task<bool> TryTransitionAsync(PlannedEvent updated, EventStatus expectedStatus, long expectedVersion,
        CancellationToken cancellationToken);
}
