using Venues.Data.Repositories;
using Venues.Domain.Entities;
using Venues.Domain.Enums;
using Xunit;

namespace Venues.UnitTests.Repositories;

public sealed class InMemoryVenueRepositoryTests
{
    private static readonly DateTimeOffset T1 = DateTimeOffset.UtcNow.AddHours(1);
    private static readonly DateTimeOffset T2 = DateTimeOffset.UtcNow.AddHours(3);
    private static readonly DateTimeOffset T3 = DateTimeOffset.UtcNow.AddHours(5);

    [Fact]
    public async Task ListRooms_ReturnsSeedRooms()
    {
        var repo = new InMemoryVenueRepository();
        var rooms = await repo.ListRoomsAsync(CancellationToken.None);
        Assert.NotEmpty(rooms);
    }

    [Fact]
    public async Task TryReserveAsync_ValidBooking_ReturnsCreated()
    {
        var repo = new InMemoryVenueRepository();
        var rooms = await repo.ListRoomsAsync(CancellationToken.None);
        var room = rooms[0];
        var booking = new VenueBooking(Guid.NewGuid(), room.Id, Guid.NewGuid(), T1, T2, 10);

        var result = await repo.TryReserveAsync(booking, room, CancellationToken.None);
        Assert.Equal(BookingWriteResult.Created, result);
    }

    [Fact]
    public async Task TryReserveAsync_OverlappingBooking_ReturnsOverlap()
    {
        var repo = new InMemoryVenueRepository();
        var rooms = await repo.ListRoomsAsync(CancellationToken.None);
        var room = rooms[0];

        var first  = new VenueBooking(Guid.NewGuid(), room.Id, Guid.NewGuid(), T1, T3, 5);
        var second = new VenueBooking(Guid.NewGuid(), room.Id, Guid.NewGuid(), T1, T2, 5);

        await repo.TryReserveAsync(first, room, CancellationToken.None);
        var result = await repo.TryReserveAsync(second, room, CancellationToken.None);

        Assert.Equal(BookingWriteResult.Overlap, result);
    }

    [Fact]
    public async Task TryReserveAsync_ExceedsCapacity_ReturnsCapacityExceeded()
    {
        var repo = new InMemoryVenueRepository();
        var rooms = await repo.ListRoomsAsync(CancellationToken.None);
        var room = rooms[0]; // capacity 30
        var booking = new VenueBooking(Guid.NewGuid(), room.Id, Guid.NewGuid(), T1, T2, 999);

        var result = await repo.TryReserveAsync(booking, room, CancellationToken.None);
        Assert.Equal(BookingWriteResult.CapacityExceeded, result);
    }

    [Fact]
    public async Task CancelAsync_ExistingBooking_SetsStatusCancelled()
    {
        var repo = new InMemoryVenueRepository();
        var rooms = await repo.ListRoomsAsync(CancellationToken.None);
        var room = rooms[0];
        var booking = new VenueBooking(Guid.NewGuid(), room.Id, Guid.NewGuid(), T1, T2, 5);

        await repo.TryReserveAsync(booking, room, CancellationToken.None);
        await repo.CancelAsync(booking.Id, CancellationToken.None);

        var fetched = await repo.GetBookingAsync(booking.Id, CancellationToken.None);
        Assert.Equal(BookingStatus.Cancelled, fetched!.Status);
    }

    [Fact]
    public async Task BackToBack_Bookings_BothCreated()
    {
        var repo = new InMemoryVenueRepository();
        var rooms = await repo.ListRoomsAsync(CancellationToken.None);
        var room = rooms[0];

        var first  = new VenueBooking(Guid.NewGuid(), room.Id, Guid.NewGuid(), T1, T2, 5);
        var second = new VenueBooking(Guid.NewGuid(), room.Id, Guid.NewGuid(), T2, T3, 5);

        var r1 = await repo.TryReserveAsync(first, room, CancellationToken.None);
        var r2 = await repo.TryReserveAsync(second, room, CancellationToken.None);

        Assert.Equal(BookingWriteResult.Created, r1);
        Assert.Equal(BookingWriteResult.Created, r2);
    }
}
