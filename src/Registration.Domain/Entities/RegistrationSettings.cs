namespace Registration.Domain.Entities;

public sealed class RegistrationSettings
{
    public Guid EventId { get; private set; }
    public int Capacity { get; private set; }
    public DateTimeOffset OpensAt { get; private set; }
    public DateTimeOffset ClosesAt { get; private set; }
    public int ActiveCount { get; private set; }

    private RegistrationSettings() { } // EF Core
    public RegistrationSettings(Guid eventId, int capacity, DateTimeOffset opensAt, DateTimeOffset closesAt)
    {
        if (eventId == Guid.Empty) throw new ArgumentException("Event ID is required.", nameof(eventId));
        if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity), "Capacity must be positive.");
        if (opensAt >= closesAt) throw new ArgumentException("Registration must close after it opens.");
        EventId = eventId;
        Capacity = capacity;
        OpensAt = opensAt.ToUniversalTime();
        ClosesAt = closesAt.ToUniversalTime();
    }
    public int RemainingCapacity => Math.Max(0, Capacity - ActiveCount);
    public bool IsOpen(DateTimeOffset now) => now >= OpensAt && now < ClosesAt;
    public bool TryReserve(DateTimeOffset now)
    {
        if (!IsOpen(now) || ActiveCount >= Capacity) return false;
        ActiveCount++;
        return true;
    }
    public void Release() { if (ActiveCount > 0) ActiveCount--; }
}

