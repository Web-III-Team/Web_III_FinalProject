using Events.Data.Context;
using Events.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Events.Data.Repositories;

/// <summary>PostgreSQL storage for the Event Planning aggregate.</summary>
public sealed class EfEventRepository(EventsDbContext context) : IEventRepository
{
    /// <inheritdoc />
    public async Task<PlannedEvent?> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            return await context.Events.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested && IsUnavailable(exception))
        {
            throw new EventStorageUnavailableException("Event storage is temporarily unavailable.", exception);
        }
    }

    /// <inheritdoc />
    public async Task AddAsync(PlannedEvent item, CancellationToken cancellationToken)
    {
        context.Events.Add(item);
        try { await context.SaveChangesAsync(cancellationToken); }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested && IsUnavailable(exception))
        {
            throw new EventStorageUnavailableException("Event storage is temporarily unavailable.", exception);
        }
    }

    /// <inheritdoc />
    public async Task<bool> TryUpdateDraftAsync(PlannedEvent updated, long expectedVersion, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (expectedVersion < 1 || expectedVersion == long.MaxValue ||
            updated.Version != expectedVersion + 1 || updated.Status != EventStatus.Draft)
            throw new ArgumentException("A draft edit must advance a positive expected version by exactly one.", nameof(updated));
        try
        {
            var changed = await context.Events
                .Where(item => item.Id == updated.Id && item.OrganizerId == updated.OrganizerId &&
                    item.Status == EventStatus.Draft && item.Version == expectedVersion)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(item => item.Title, updated.Title)
                    .SetProperty(item => item.Description, updated.Description)
                    .SetProperty(item => item.StartsAt, updated.StartsAt)
                    .SetProperty(item => item.EndsAt, updated.EndsAt)
                    .SetProperty(item => item.Version, updated.Version), cancellationToken);
            return changed == 1;
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested && IsUnavailable(exception))
        {
            throw new EventStorageUnavailableException("Event storage is temporarily unavailable.", exception);
        }
    }

    /// <inheritdoc />
    public async Task<bool> TryTransitionAsync(PlannedEvent updated, EventStatus expectedStatus,
        long expectedVersion, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var allowedTransition =
            (expectedStatus == EventStatus.Draft && updated.Status == EventStatus.Published) ||
            ((expectedStatus is EventStatus.Draft or EventStatus.Published) && updated.Status == EventStatus.Cancelled);
        if (expectedVersion < 1 || expectedVersion == long.MaxValue ||
            updated.Version != expectedVersion + 1 || !allowedTransition)
            throw new ArgumentException("A lifecycle transition must be allowed and advance the expected revision by exactly one.", nameof(updated));
        try
        {
            var changed = await context.Events
                .Where(item => item.Id == updated.Id && item.OrganizerId == updated.OrganizerId &&
                    item.Status == expectedStatus && item.Version == expectedVersion)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(item => item.Status, updated.Status)
                    .SetProperty(item => item.Version, updated.Version), cancellationToken);
            return changed == 1;
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested && IsUnavailable(exception))
        {
            throw new EventStorageUnavailableException("Event storage is temporarily unavailable.", exception);
        }
    }

    private static bool IsUnavailable(Exception exception) => exception switch
    {
        NpgsqlException npgsql => npgsql.IsTransient,
        TimeoutException => true,
        DbUpdateException { InnerException: { } inner } => IsUnavailable(inner),
        _ => false
    };
}
