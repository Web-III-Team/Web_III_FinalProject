namespace Venues.Api.Contracts;

public sealed record CreateBookingRequest(
    Guid RoomId,
    Guid EventId,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    int ExpectedAttendees);
