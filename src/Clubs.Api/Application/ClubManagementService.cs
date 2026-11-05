using Clubs.Api.Contracts;
using Clubs.Data.Repositories;
using Clubs.Domain.Entities;

namespace Clubs.Api.Application;

/// <summary>Result of assigning an organizer.</summary>
/// <param name="Assignment">Assignment DTO on success.</param>
/// <param name="Failure">Expected failure or None.</param>
public sealed record OrganizerOperationResult(OrganizerAssignmentResponse? Assignment, ClubFailure Failure);

/// <summary>Result of reading club eligibility.</summary>
/// <param name="Eligibility">Eligibility DTO on success.</param>
/// <param name="Failure">Expected failure or None.</param>
public sealed record EligibilityOperationResult(ClubEligibilityResponse? Eligibility, ClubFailure Failure);

public sealed partial class ClubService
{
    /// <summary>Assigns an organizer after validating both identifiers, including inactive clubs.</summary>
    public async Task<OrganizerOperationResult> AssignOrganizerAsync(string id, string? organizerId, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (!TryId(id, out var clubId)) return new(null, ClubFailure.InvalidId);
        if (!TryId(organizerId, out var organizer)) return new(null, ClubFailure.InvalidOrganizerId);
        var assignment = new ClubOrganizer(clubId, organizer);
        try
        {
            var outcome = await repository().TryAddOrganizerAsync(assignment, ct);
            return outcome switch
            {
                OrganizerWriteResult.Added => new(new(clubId, organizer), ClubFailure.None),
                OrganizerWriteResult.Duplicate => new(null, ClubFailure.DuplicateOrganizer),
                OrganizerWriteResult.ClubNotFound => new(null, ClubFailure.NotFound),
                _ => throw new InvalidOperationException("Unexpected organizer write result.")
            };
        }
        catch (ClubStorageUnavailableException) { return new(null, ClubFailure.StorageUnavailable); }
    }

    /// <summary>Sets club status without discarding organizer assignments.</summary>
    public async Task<ClubOperationResult> SetStatusAsync(string id, bool? isActive, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (!TryId(id, out var clubId)) return new(null, ClubFailure.InvalidId);
        if (isActive is null) return new(null, ClubFailure.InvalidStatus);
        try
        {
            var club = await repository().SetActiveAsync(clubId, isActive.Value, ct);
            return club is null ? new(null, ClubFailure.NotFound) : new(Map(club), ClubFailure.None);
        }
        catch (ClubStorageUnavailableException) { return new(null, ClubFailure.StorageUnavailable); }
    }

    /// <summary>Reads active state and assignment membership from the repository's consistent snapshot.</summary>
    public async Task<EligibilityOperationResult> GetEligibilityAsync(string id, string? organizerId, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (!TryId(id, out var clubId)) return new(null, ClubFailure.InvalidId);
        if (!TryId(organizerId, out var organizer)) return new(null, ClubFailure.InvalidOrganizerId);
        try
        {
            var eligibility = await repository().GetEligibilityAsync(clubId, organizer, ct);
            return eligibility is null ? new(null, ClubFailure.NotFound)
                : new(new(eligibility.ClubId, eligibility.OrganizerId, eligibility.IsActive, eligibility.IsOrganizer), ClubFailure.None);
        }
        catch (ClubStorageUnavailableException) { return new(null, ClubFailure.StorageUnavailable); }
    }

    private static bool TryId(string? value, out Guid id) => Guid.TryParse(value, out id) && id != Guid.Empty;
}
