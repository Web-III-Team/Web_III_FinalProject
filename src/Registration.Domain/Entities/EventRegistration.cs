namespace Registration.Domain.Entities;

public sealed class EventRegistration
{
    public Guid Id { get; private set; }
    public Guid EventId { get; private set; }
    public Guid StudentId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? CancelledAt { get; private set; }
    public string Status => CancelledAt is null ? "active" : "cancelled";
    private EventRegistration() { }
    public EventRegistration(Guid id, Guid eventId, Guid studentId, DateTimeOffset createdAt)
    {
        if (id == Guid.Empty || eventId == Guid.Empty || studentId == Guid.Empty)
            throw new ArgumentException("Registration IDs must be nonempty.");
        Id = id;
        EventId = eventId;
        StudentId = studentId;
        CreatedAt = createdAt.ToUniversalTime();
    }
    public bool Cancel(DateTimeOffset now)
    {
        if (CancelledAt is not null) return false;
        CancelledAt = now.ToUniversalTime();
        return true;
    }
}

