using Venues.Domain.Entities;
using Venues.Domain.Enums;

namespace Venues.Domain.Services;

/// <summary>
/// Repository interface for the Venue Booking service. Implementations live in Venues.Data.
/// </summary>
public interface IVenueRepository
{
    // Rooms
    Task<IReadOnlyList<Room>> ListRoomsAsync(CancellationToken ct);
    Task<Room?> GetRoomAsync(Guid id, CancellationToken ct);

    // Bookings
    Task<VenueBooking?> GetBookingAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<VenueBooking>> GetOverlappingAsync(
        Guid roomId, DateTimeOffset start, DateTimeOffset end, CancellationToken ct);
    Task<BookingWriteResult> TryReserveAsync(VenueBooking booking, Room room, CancellationToken ct);
    Task CancelAsync(Guid bookingId, CancellationToken ct);
}
