namespace Clubs.Api.Contracts;

/// <summary>Public Club Registry representation.</summary>
/// <param name="Id">Unique club identifier.</param>
/// <param name="Name">Trimmed display name.</param>
/// <param name="IsActive">Whether the club is active.</param>
public sealed record ClubResponse(Guid Id, string Name, bool IsActive);
