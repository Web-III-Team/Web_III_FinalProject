namespace Clubs.Api.Contracts;

/// <summary>Stable API error contract without internal diagnostics.</summary>
/// <param name="Status">HTTP status code.</param>
/// <param name="Title">Safe human-readable description.</param>
/// <param name="Code">Stable machine-readable error code.</param>
public sealed record ApiErrorResponse(int Status, string Title, string Code);
