namespace Attendance.Domain.Entities;

public sealed class AttendanceRecord
{
    private AttendanceRecord() { }
    public AttendanceRecord(Guid id, Guid eventId, Guid registrationId, Guid studentId, DateTimeOffset checkedInAt)
    {
        if (id == Guid.Empty || eventId == Guid.Empty || registrationId == Guid.Empty || studentId == Guid.Empty)
            throw new ArgumentException("Attendance identifiers are required.");
        Id = id;
        EventId = eventId;
        RegistrationId = registrationId;
        StudentId = studentId;
        CheckedInAt = checkedInAt.ToUniversalTime();
    }
    public Guid Id { get; private set; }
    public Guid EventId { get; private set; }
    public Guid RegistrationId { get; private set; }
    public Guid StudentId { get; private set; }
    public DateTimeOffset CheckedInAt { get; private set; }
}
