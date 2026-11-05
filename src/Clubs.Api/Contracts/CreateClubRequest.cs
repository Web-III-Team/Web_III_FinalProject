namespace Clubs.Api.Contracts;

/// <summary>Input for creating a club; its name is validated by the domain.</summary>
/// <param name="Name">Proposed display name.</param>
public sealed record CreateClubRequest(string? Name);
