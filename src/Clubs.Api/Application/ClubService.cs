using Clubs.Api.Contracts;
using Clubs.Data.Repositories;
using Clubs.Domain.Entities;
using Clubs.Domain.Exceptions;

namespace Clubs.Api.Application;

/// <summary>Expected outcomes of a Club Registry application operation.</summary>
public enum ClubFailure
{
    /// <summary>The operation succeeded.</summary>
    None,
    /// <summary>The proposed name violates domain rules.</summary>
    InvalidName,
    /// <summary>The club identifier is malformed or zero.</summary>
    InvalidId,
    /// <summary>The organizer identifier is malformed or zero.</summary>
    InvalidOrganizerId,
    /// <summary>The requested status is missing.</summary>
    InvalidStatus,
    /// <summary>The organizer is already assigned to this club.</summary>
    DuplicateOrganizer,
    /// <summary>The canonical name is already used.</summary>
    DuplicateName,
    /// <summary>The requested club does not exist.</summary>
    NotFound,
    /// <summary>Persistence is not available.</summary>
    StorageUnavailable
}

/// <summary>Application result independent of HTTP transport types.</summary>
/// <param name="Club">The result DTO, when successful.</param>
/// <param name="Failure">An expected failure or None.</param>
public sealed record ClubOperationResult(ClubResponse? Club, ClubFailure Failure);

/// <summary>Coordinates club validation, storage and response mapping.</summary>
/// <param name="repository">Scoped deferred repository resolution, so validation precedes persistence.</param>
public sealed partial class ClubService(Func<IClubRepository> repository)
{
    /// <summary>Creates an active club if its canonical name is available.</summary>
    public async Task<ClubOperationResult> CreateAsync(string? name, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Club club;
        try { club = new Club(Guid.NewGuid(), name); }
        catch (ClubDomainException) { return new(null, ClubFailure.InvalidName); }

        try
        {
            var added = await repository().TryAddAsync(club, cancellationToken);
            return added ? new(Map(club), ClubFailure.None) : new(null, ClubFailure.DuplicateName);
        }
        catch (ClubStorageUnavailableException) { return new(null, ClubFailure.StorageUnavailable); }
    }

    /// <summary>Retrieves one club after validating the public identifier.</summary>
    public async Task<ClubOperationResult> GetAsync(string id, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!Guid.TryParse(id, out var clubId) || clubId == Guid.Empty)
            return new(null, ClubFailure.InvalidId);
        try
        {
            var club = await repository().GetAsync(clubId, cancellationToken);
            return club is null ? new(null, ClubFailure.NotFound) : new(Map(club), ClubFailure.None);
        }
        catch (ClubStorageUnavailableException) { return new(null, ClubFailure.StorageUnavailable); }
    }

    private static ClubResponse Map(Club club) => new(club.Id, club.Name, club.IsActive);
}
