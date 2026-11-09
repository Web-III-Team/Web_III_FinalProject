using Clubs.Domain.Exceptions;

namespace Clubs.Domain.Entities;

/// <summary>An organizer assignment owned by Club Registry; organizer identity is an external reference.</summary>
public sealed class ClubOrganizer
{
    private ClubOrganizer() { }

    /// <summary>Creates an assignment between nonzero club and organizer identifiers.</summary>
    public ClubOrganizer(Guid clubId, Guid organizerId)
    {
        if (clubId == Guid.Empty || organizerId == Guid.Empty)
            throw new ClubDomainException("Club and organizer IDs must be nonzero.");
        ClubId = clubId;
        OrganizerId = organizerId;
    }

    /// <summary>The locally owned club.</summary>
    public Guid ClubId { get; private set; }
    /// <summary>The external organizer identity; no cross-service foreign key.</summary>
    public Guid OrganizerId { get; private set; }
}
