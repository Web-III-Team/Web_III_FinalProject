using Venues.Domain.Entities;
using Venues.Domain.Enums;
using Venues.Domain.Services;

namespace Venues.Data.Repositories;

/// <summary>
/// In-memory repository for development and unit testing. Not a fallback for database failures.
/// </summary>
public sealed class InMemoryVenueRepository : IVenueRepository
{
    private readonly List<Room> _rooms;
    private readonly List<VenueBooking> _bookings = new();

    public InMemoryVenueRepository()
    {
        // Seed a few sample rooms
        _rooms = new List<Room>
        {
            new(Guid.Parse("aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa"), "Room 101", "Herzberg", 30),
            new(Guid.Parse("bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbbb"), "Room 202", "Herzberg", 60),
            new(Guid.Parse("cccccccc-cccc-4ccc-8ccc-cccccccccccc"), "Auditorium A", "Stewart Hall", 200),
        };
    }

    public Task<IReadOnlyList<Room>> ListRoomsAsync(CancellationToken ct)
        => Task.FromResult<IReadOnlyList<Room>>(_rooms.AsReadOnly());

    public Task<Room?> GetRoomAsync(Guid id, CancellationToken ct)
        => Task.FromResult(_rooms.FirstOrDefault(r => r.Id == id));

    public Task<VenueBooking?> GetBookingAsync(Guid id, CancellationToken ct)
        => Task.FromResult(_bookings.FirstOrDefault(b => b.Id == id));

    public Task<IReadOnlyList<VenueBooking>> GetOverlappingAsync(
        Guid roomId, DateTimeOffset start, DateTimeOffset end, CancellationToken ct)
    {
        var overlaps = _bookings
            .Where(b => b.RoomId == roomId
                        && b.Status == BookingStatus.Active
                        && b.StartsAt < end
                        && b.EndsAt > start)
            .ToList();
        return Task.FromResult<IReadOnlyList<VenueBooking>>(overlaps);
    }

    public async Task<BookingWriteResult> TryReserveAsync(
        VenueBooking booking, Room room, CancellationToken ct)
    {
        var overlaps = await GetOverlappingAsync(booking.RoomId, booking.StartsAt, booking.EndsAt, ct);
        if (overlaps.Count > 0) return BookingWriteResult.Overlap;

        if (!room.CanAccommodate(booking.ExpectedAttendees))
            return BookingWriteResult.CapacityExceeded;

        _bookings.Add(booking);
        return BookingWriteResult.Created;
    }

    public Task CancelAsync(Guid bookingId, CancellationToken ct)
    {
        var booking = _bookings.FirstOrDefault(b => b.Id == bookingId);
        booking?.Cancel();
        return Task.CompletedTask;
    }
}
