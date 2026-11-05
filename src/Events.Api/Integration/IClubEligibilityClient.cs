namespace Events.Api.Integration;

/// <summary>Expected outcomes of the protected Club Registry eligibility lookup.</summary>
public enum ClubEligibilityResult
{
    /// <summary>The club is active and the organizer is assigned.</summary>
    Eligible,
    /// <summary>The club does not exist.</summary>
    ClubNotFound,
    /// <summary>The club is inactive.</summary>
    Inactive,
    /// <summary>The organizer is not assigned.</summary>
    NotOrganizer,
    /// <summary>The dependency is unavailable or its response cannot be trusted.</summary>
    Unavailable
}

/// <summary>Reads Club Registry eligibility over its protected public HTTP contract.</summary>
public interface IClubEligibilityClient
{
    /// <summary>Checks the requested IDs while forwarding only the validated caller's bearer token.</summary>
    Task<ClubEligibilityResult> CheckAsync(Guid clubId, Guid organizerId, string bearerToken, CancellationToken ct);
}
