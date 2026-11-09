namespace Clubs.Data.Repositories;

/// <summary>One-snapshot eligibility facts for a club and external organizer.</summary>
/// <param name="ClubId">The locally owned club.</param>
/// <param name="OrganizerId">The external organizer reference.</param>
/// <param name="IsActive">Whether the club is active.</param>
/// <param name="IsOrganizer">Whether the organizer is assigned.</param>
public sealed record ClubEligibility(Guid ClubId, Guid OrganizerId, bool IsActive, bool IsOrganizer);
