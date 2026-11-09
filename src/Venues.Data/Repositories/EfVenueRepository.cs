using Microsoft.EntityFrameworkCore;
using Venues.Data.Context;
using Venues.Domain.Entities;
using Venues.Domain.Enums;
using Venues.Domain.Services;

namespace Venues.Data.Repositories;

/// <summary>
/// Production EF Core repository backed by Supabase PostgreSQL (venues schema).
/// </summary>
public sealed class EfVenueRepository : IVenueRepository
{
    private readonly VenuesDbContext _db;

    public EfVenueRepository(VenuesDbContext db) => _db = db;

    public async Task<IReadOnlyList<Room>> ListRoomsAsync(CancellationToken ct)
        => await _db.Rooms.AsNoTracking().OrderBy(r => r.Name).ToListAsync(ct);

    public async Task<Room?> GetRoomAsync(Guid id, CancellationToken ct)
        => await _db.Rooms.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id, ct);

    public async Task<VenueBooking?> GetBookingAsync(Guid id, CancellationToken ct)
        => await _db.VenueBookings.AsNoTracking().FirstOrDefaultAsync(b => b.Id == id, ct);

    public async Task<IReadOnlyList<VenueBooking>> GetOverlappingAsync(
        Guid roomId, DateTimeOffset start, DateTimeOffset end, CancellationToken ct)
    {
        return await _db.VenueBookings
            .AsNoTracking()
            .Where(b => b.RoomId == roomId
                        && b.Status == BookingStatus.Active
                        && b.StartsAt < end
                        && b.EndsAt > start)
            .ToListAsync(ct);
    }

    public async Task<BookingWriteResult> TryReserveAsync(
        VenueBooking booking, Room room, CancellationToken ct)
    {
        // All checks inside a serializable transaction to prevent double-booking
        await using var tx = await _db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, ct);
        try
        {
            var overlaps = await GetOverlappingAsync(booking.RoomId, booking.StartsAt, booking.EndsAt, ct);
            if (overlaps.Count > 0) return BookingWriteResult.Overlap;

            if (!room.CanAccommodate(booking.ExpectedAttendees))
                return BookingWriteResult.CapacityExceeded;

            _db.VenueBookings.Add(booking);
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return BookingWriteResult.Created;
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    public async Task CancelAsync(Guid bookingId, CancellationToken ct)
    {
        var booking = await _db.VenueBookings.FirstOrDefaultAsync(b => b.Id == bookingId, ct);
        if (booking is null) return;
        booking.Cancel();
        await _db.SaveChangesAsync(ct);
    }
}
