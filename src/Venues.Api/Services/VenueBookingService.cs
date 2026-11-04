using Venues.Api.Contracts;
using Venues.Domain.Entities;
using Venues.Domain.Enums;
using Venues.Domain.Services;

namespace Venues.Api.Services;

/// <summary>
/// Application orchestration service for venue bookings.
/// Coordinates domain validation, repository calls, and DTO mapping.
/// </summary>
public sealed class VenueBookingService
{
    private readonly IVenueRepository _repo;

    public VenueBookingService(IVenueRepository repo) => _repo = repo;

    public async Task<IReadOnlyList<RoomResponse>> ListRoomsAsync(CancellationToken ct)
    {
        var rooms = await _repo.ListRoomsAsync(ct);
        return rooms.Select(MapRoom).ToList();
    }

    public async Task<(BookingResponse? booking, string? errorCode, string? errorTitle)> CreateBookingAsync(
        CreateBookingRequest req, CancellationToken ct)
    {
        // Validate time range
        if (req.EndsAt <= req.StartsAt)
            return (null, "invalid_time_range", "End time must be after start time");

        if (req.ExpectedAttendees <= 0)
            return (null, "invalid_attendees", "Expected attendees must be greater than zero");

        var room = await _repo.GetRoomAsync(req.RoomId, ct);
        if (room is null) return (null, "room_not_found", "Room not found");

        var booking = new VenueBooking(
            Guid.NewGuid(), req.RoomId, req.EventId,
            req.StartsAt, req.EndsAt, req.ExpectedAttendees);

        var result = await _repo.TryReserveAsync(booking, room, ct);

        return result switch
        {
            BookingWriteResult.Created       => (MapBooking(booking), null, null),
            BookingWriteResult.Overlap       => (null, "booking_overlap", "The room is already booked for this time"),
            BookingWriteResult.CapacityExceeded => (null, "capacity_exceeded", "Expected attendees exceed room capacity"),
            BookingWriteResult.RoomNotFound  => (null, "room_not_found", "Room not found"),
            _                                => (null, "unexpected_error", "An unexpected error occurred")
        };
    }

    public async Task<BookingResponse?> GetBookingAsync(Guid id, CancellationToken ct)
    {
        var booking = await _repo.GetBookingAsync(id, ct);
        return booking is null ? null : MapBooking(booking);
    }

    public async Task<(bool found, string? errorCode, string? errorTitle)> CancelBookingAsync(
        Guid id, CancellationToken ct)
    {
        var booking = await _repo.GetBookingAsync(id, ct);
        if (booking is null) return (false, "booking_not_found", "Booking not found");
        if (booking.Status == BookingStatus.Cancelled)
            return (false, "already_cancelled", "Booking is already cancelled");

        await _repo.CancelAsync(id, ct);
        return (true, null, null);
    }

    private static RoomResponse MapRoom(Domain.Entities.Room r)
        => new(r.Id, r.Name, r.Building, r.Capacity);

    private static BookingResponse MapBooking(VenueBooking b)
        => new(b.Id, b.RoomId, b.EventId, b.StartsAt, b.EndsAt,
               b.ExpectedAttendees, b.Status.ToString(), b.CreatedAt);
}
