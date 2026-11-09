using Venues.Domain.Enums;
using Venues.Domain.Exceptions;

namespace Venues.Domain.Entities;

public sealed class VenueBooking
{
    public Guid Id { get; private set; }
    public Guid RoomId { get; private set; }
    public Guid EventId { get; private set; }
    public DateTimeOffset StartsAt { get; private set; }
    public DateTimeOffset EndsAt { get; private set; }
    public int ExpectedAttendees { get; private set; }
    public BookingStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    // EF Core constructor
    private VenueBooking() { Id = Guid.Empty; }

    public VenueBooking(
        Guid id,
        Guid roomId,
        Guid eventId,
        DateTimeOffset startsAt,
        DateTimeOffset endsAt,
        int expectedAttendees)
    {
        if (id == Guid.Empty) throw new VenueDomainException("Booking ID must not be empty.", "invalid_booking_id");
        if (roomId == Guid.Empty) throw new VenueDomainException("Room ID is required.", "invalid_room_id");
        if (eventId == Guid.Empty) throw new VenueDomainException("Event ID is required.", "invalid_event_id");
        if (endsAt <= startsAt) throw new VenueDomainException("End time must be after start time.", "invalid_time_range");
        if (expectedAttendees <= 0) throw new VenueDomainException("Expected attendees must be greater than zero.", "invalid_attendees");

        Id = id;
        RoomId = roomId;
        EventId = eventId;
        StartsAt = startsAt;
        EndsAt = endsAt;
        ExpectedAttendees = expectedAttendees;
        Status = BookingStatus.Active;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    /// <summary>
    /// Returns true when this booking's time window overlaps with the given window.
    /// Back-to-back bookings (one ends exactly when another starts) are allowed.
    /// </summary>
    public bool OverlapsWith(DateTimeOffset start, DateTimeOffset end)
        => start < EndsAt && end > StartsAt;

    public void Cancel()
    {
        if (Status == BookingStatus.Cancelled)
            throw new VenueDomainException("Booking is already cancelled.", "already_cancelled");
        Status = BookingStatus.Cancelled;
    }
}
