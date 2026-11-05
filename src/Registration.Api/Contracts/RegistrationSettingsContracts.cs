namespace Registration.Api.Contracts;
public sealed record ConfigureRegistrationRequest(Guid EventId, int Capacity, DateTimeOffset OpensAt, DateTimeOffset ClosesAt);
public sealed record RegistrationSettingsResponse(Guid EventId, int Capacity, DateTimeOffset OpensAt, DateTimeOffset ClosesAt, int RemainingCapacity);
public sealed record ApiErrorResponse(int Status, string Title, string Code);

