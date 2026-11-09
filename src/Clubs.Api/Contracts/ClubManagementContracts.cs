namespace Clubs.Api.Contracts;

/// <summary>Input for assigning an external organizer identity.</summary>
/// <param name="OrganizerId">A nonzero organizer UUID, validated by the application.</param>
public sealed record AssignOrganizerRequest(string? OrganizerId);

/// <summary>Input requiring an explicit active/inactive choice.</summary>
/// <param name="IsActive">Desired status; null or omission is invalid.</param>
public sealed record SetClubStatusRequest(bool? IsActive);

/// <summary>Public representation of an organizer assignment.</summary>
/// <param name="ClubId">The owning club.</param>
/// <param name="OrganizerId">The external organizer identity.</param>
public sealed record OrganizerAssignmentResponse(Guid ClubId, Guid OrganizerId);

/// <summary>Independent club-state and organizer-membership flags for eligibility decisions.</summary>
/// <param name="ClubId">The requested club.</param>
/// <param name="OrganizerId">The requested organizer.</param>
/// <param name="IsActive">Whether the club is active.</param>
/// <param name="IsOrganizer">Whether the organizer is assigned to this club.</param>
public sealed record ClubEligibilityResponse(Guid ClubId, Guid OrganizerId, bool IsActive, bool IsOrganizer);
