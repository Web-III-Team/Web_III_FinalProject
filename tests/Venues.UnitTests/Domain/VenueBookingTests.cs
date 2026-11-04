using Venues.Domain.Entities;
using Venues.Domain.Enums;
using Venues.Domain.Exceptions;
using Xunit;

namespace Venues.UnitTests.Domain;

public sealed class VenueBookingTests
{
    private static readonly DateTimeOffset Start = DateTimeOffset.UtcNow.AddHours(1);
    private static readonly DateTimeOffset End   = DateTimeOffset.UtcNow.AddHours(3);

    private static VenueBooking Valid() =>
        new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Start, End, 20);

    [Fact]
    public void Constructor_ValidArgs_CreatesActiveBooking()
    {
        var b = Valid();
        Assert.Equal(BookingStatus.Active, b.Status);
    }

    [Fact]
    public void Constructor_EndBeforeStart_Throws()
        => Assert.Throws<VenueDomainException>(() =>
            new VenueBooking(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), End, Start, 5));

    [Fact]
    public void Constructor_ZeroAttendees_Throws()
        => Assert.Throws<VenueDomainException>(() =>
            new VenueBooking(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Start, End, 0));

    [Fact]
    public void Cancel_ActiveBooking_SetsStatusCancelled()
    {
        var b = Valid();
        b.Cancel();
        Assert.Equal(BookingStatus.Cancelled, b.Status);
    }

    [Fact]
    public void Cancel_AlreadyCancelled_Throws()
    {
        var b = Valid();
        b.Cancel();
        Assert.Throws<VenueDomainException>(() => b.Cancel());
    }

    [Theory]
    [InlineData(1, 2, 1, 3, true)]   // contained overlap
    [InlineData(1, 3, 2, 4, true)]   // partial overlap
    [InlineData(1, 2, 2, 3, false)]  // back-to-back (allowed)
    [InlineData(3, 4, 1, 2, false)]  // no overlap
    public void OverlapsWith_VariousCases(int bStart, int bEnd, int qStart, int qEnd, bool expected)
    {
        var origin = DateTimeOffset.UtcNow;
        var b = new VenueBooking(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            origin.AddHours(bStart), origin.AddHours(bEnd), 5);

        Assert.Equal(expected, b.OverlapsWith(origin.AddHours(qStart), origin.AddHours(qEnd)));
    }
}
