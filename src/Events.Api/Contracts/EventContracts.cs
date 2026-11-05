namespace Events.Api.Contracts;

/// <summary>Input for a draft owned by the current authenticated organizer.</summary>
public sealed record CreateEventRequest(string? ClubId, string? OrganizerId, string? Title,
    string? Description, DateTimeOffset? StartsAt, DateTimeOffset? EndsAt);

/// <summary>Editable draft fields and the expected revision; ownership is immutable.</summary>
public sealed record UpdateEventRequest(string? Title, string? Description,
    DateTimeOffset? StartsAt, DateTimeOffset? EndsAt, long? Version);

/// <summary>The revision the caller expects before changing an event's lifecycle state.</summary>
public sealed record EventTransitionRequest(long? Version);

/// <summary>Public event contract, including concurrency revision.</summary>
public sealed record EventResponse(Guid Id, Guid ClubId, Guid OrganizerId, string Title,
    string? Description, DateTimeOffset StartsAt, DateTimeOffset EndsAt, string Status, long Version);

/// <summary>A safe, stable business-error response.</summary>
public sealed record ApiErrorResponse(int Status, string Title, string Code);
