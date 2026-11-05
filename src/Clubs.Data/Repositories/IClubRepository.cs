using Clubs.Domain.Entities;

namespace Clubs.Data.Repositories;

/// <summary>Storage operations for the Club Registry service.</summary>
public interface IClubRepository
{
    /// <summary>Reads one club, or null when it does not exist.</summary>
    Task<Club?> GetAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Inserts a club, returning false only when its normalized name already exists.</summary>
    Task<bool> TryAddAsync(Club club, CancellationToken cancellationToken);
}
