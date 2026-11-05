using Clubs.Domain.Entities;

namespace Clubs.Data.Repositories;

/// <summary>Storage operations for the Club Registry service.</summary>
public interface IClubRepository
{
    /// <summary>Reads one club, or null when it does not exist.</summary>
    Task<Club?> GetAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Inserts a club, returning false only when its normalized name already exists.</summary>
    Task<bool> TryAddAsync(Club club, CancellationToken cancellationToken);

    /// <summary>Atomically inserts an assignment, distinguishing duplicate and missing-club conflicts.</summary>
    Task<OrganizerWriteResult> TryAddOrganizerAsync(ClubOrganizer assignment, CancellationToken cancellationToken);

    /// <summary>Sets a club's active status, or returns null when the club does not exist.</summary>
    Task<Club?> SetActiveAsync(Guid clubId, bool isActive, CancellationToken cancellationToken);

    /// <summary>Reads active status and organizer membership from one database snapshot.</summary>
    Task<ClubEligibility?> GetEligibilityAsync(Guid clubId, Guid organizerId, CancellationToken cancellationToken);
}
