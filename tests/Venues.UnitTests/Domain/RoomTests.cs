using Venues.Domain.Entities;
using Venues.Domain.Exceptions;
using Xunit;

namespace Venues.UnitTests.Domain;

public sealed class RoomTests
{
    private static readonly Guid ValidId = Guid.NewGuid();

    [Fact]
    public void Constructor_ValidArgs_CreatesRoom()
    {
        var room = new Room(ValidId, "Room 101", "Herzberg", 30);
        Assert.Equal("Room 101", room.Name);
        Assert.Equal(30, room.Capacity);
    }

    [Fact]
    public void Constructor_EmptyId_Throws()
        => Assert.Throws<VenueDomainException>(() => new Room(Guid.Empty, "X", "Y", 10));

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Constructor_BlankName_Throws(string name)
        => Assert.Throws<VenueDomainException>(() => new Room(ValidId, name, "Y", 10));

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_NonPositiveCapacity_Throws(int cap)
        => Assert.Throws<VenueDomainException>(() => new Room(ValidId, "X", "Y", cap));

    [Theory]
    [InlineData(30, 30, true)]
    [InlineData(30, 29, true)]
    [InlineData(30, 31, false)]
    public void CanAccommodate_VariousAttendees(int capacity, int attendees, bool expected)
    {
        var room = new Room(ValidId, "R", "B", capacity);
        Assert.Equal(expected, room.CanAccommodate(attendees));
    }
}
