using Profile.Domain.Entities;

namespace Profile.Data.Repositories;

/// <summary>Persists user profiles.</summary>
public interface IProfileRepository
{
    /// <summary>Returns the user's profile, or <c>null</c> when none exists.</summary>
    /// <exception cref="ProfileRepositoryUnavailableException">The database can't be reached.</exception>
    Task<UserProfile?> GetAsync(Guid userId, CancellationToken ct);

    /// <summary>Inserts or updates the profile.</summary>
    /// <exception cref="ProfileRepositoryUnavailableException">The database can't be reached or rejected the write.</exception>
    Task SaveAsync(UserProfile profile, CancellationToken ct);
}

/// <summary>The profile database is unreachable or misconfigured. The message never contains connection details.</summary>
public sealed class ProfileRepositoryUnavailableException(string message, Exception? inner = null)
    : Exception(message, inner);
