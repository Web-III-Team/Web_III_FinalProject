namespace Registration.Api.Contracts;
public sealed record ConfigureRegistrationRequest(Guid EventId, int Capacity, DateTimeOffset OpensAt, DateTimeOffset ClosesAt);
public sealed record RegistrationSettingsResponse(Guid EventId, int Capacity, DateTimeOffset OpensAt, DateTimeOffset ClosesAt, int RemainingCapacity);
public sealed record ApiErrorResponse(int Status, string Title, string Code);
public sealed record RegisterForEventRequest(Guid EventId);
public sealed record EventRegistrationResponse(Guid Id, Guid EventId, Guid StudentId, string Status,
    DateTimeOffset CreatedAt, DateTimeOffset? CancelledAt);

