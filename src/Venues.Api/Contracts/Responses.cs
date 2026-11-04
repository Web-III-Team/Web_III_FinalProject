using Venues.Domain.Enums;

namespace Venues.Api.Contracts;

public sealed record RoomResponse(
    Guid Id,
    string Name,
    string Building,
    int Capacity);

public sealed record BookingResponse(
    Guid Id,
    Guid RoomId,
    Guid EventId,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    int ExpectedAttendees,
    string Status,
    DateTimeOffset CreatedAt);

public sealed record ApiErrorResponse(
    int Status,
    string Title,
    string Code);
