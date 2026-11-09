namespace Venues.Domain.Enums;

public enum BookingWriteResult
{
    Created,
    Overlap,
    RoomNotFound,
    CapacityExceeded
}
