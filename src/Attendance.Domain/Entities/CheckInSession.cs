namespace Attendance.Domain.Entities;

public sealed class CheckInSession
{
    private CheckInSession() { }
    public CheckInSession(Guid eventId, DateTimeOffset openedAt)
    {
        if (eventId == Guid.Empty) throw new ArgumentException("Event ID is required.", nameof(eventId));
        EventId = eventId;
        OpenedAt = openedAt.ToUniversalTime();
    }
    public Guid EventId { get; private set; }
    public DateTimeOffset OpenedAt { get; private set; }
    public DateTimeOffset? ClosedAt { get; private set; }
    public string Status => ClosedAt is null ? "open" : "closed";
    public bool Close(DateTimeOffset now)
    {
        if (ClosedAt is not null) return false;
        ClosedAt = now.ToUniversalTime();
        return true;
    }
}
