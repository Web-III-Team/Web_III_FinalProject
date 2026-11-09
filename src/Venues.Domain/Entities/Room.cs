using Venues.Domain.Exceptions;

namespace Venues.Domain.Entities;

public sealed class Room
{
    public Guid Id { get; private set; }
    public string Name { get; private set; }
    public string Building { get; private set; }
    public int Capacity { get; private set; }

    // EF Core constructor
    private Room() { Id = Guid.Empty; Name = string.Empty; Building = string.Empty; }

    public Room(Guid id, string name, string building, int capacity)
    {
        if (id == Guid.Empty) throw new VenueDomainException("Room ID must not be empty.", "invalid_room_id");
        if (string.IsNullOrWhiteSpace(name)) throw new VenueDomainException("Room name is required.", "invalid_room_name");
        if (string.IsNullOrWhiteSpace(building)) throw new VenueDomainException("Building name is required.", "invalid_building");
        if (capacity <= 0) throw new VenueDomainException("Room capacity must be greater than zero.", "invalid_capacity");

        Id = id;
        Name = name.Trim();
        Building = building.Trim();
        Capacity = capacity;
    }

    /// <summary>
    /// Returns true when the requested attendance count fits within this room's capacity.
    /// </summary>
    public bool CanAccommodate(int expectedAttendees) => expectedAttendees <= Capacity;
}
