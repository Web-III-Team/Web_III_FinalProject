namespace Profile.Api.Contracts;

/// <summary>A user's profile. <c>PictureUrl</c> is this API's own route, never a storage URL, and never contains a token.</summary>
public sealed record ProfileResponse(
    Guid UserId,
    bool HasPicture,
    string? PictureUrl,
    string? PictureContentType,
    DateTimeOffset UpdatedAt);

/// <summary>Error body shared with the other services.</summary>
public sealed record ApiErrorResponse(int Status, string Title, string Code);

/// <summary>Liveness response.</summary>
public sealed record HealthResponse(string Service, string Status);
