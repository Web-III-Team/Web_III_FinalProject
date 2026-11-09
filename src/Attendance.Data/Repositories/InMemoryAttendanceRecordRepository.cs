using Attendance.Domain.Entities;
using Attendance.Domain.Services;

namespace Attendance.Data.Repositories;

public sealed class InMemoryAttendanceRecordRepository(ICheckInSessionRepository sessions) : IAttendanceRecordRepository
{
    private readonly object gate = new();
    private readonly Dictionary<Guid, AttendanceRecord> records = new();
    public Task<(CheckInWriteResult Result, AttendanceRecord? Record)> TryAddAsync(
        Guid eventId, Guid registrationId, Guid studentId, DateTimeOffset now, CancellationToken ct)
    {
        lock (gate)
        {
            var session = sessions.GetAsync(eventId, ct).GetAwaiter().GetResult();
            if (session is null) return Task.FromResult((CheckInWriteResult.SessionMissing, (AttendanceRecord?)null));
            if (session.ClosedAt is not null) return Task.FromResult((CheckInWriteResult.SessionClosed, (AttendanceRecord?)null));
            if (records.Values.Any(x => x.RegistrationId == registrationId))
                return Task.FromResult((CheckInWriteResult.Duplicate, (AttendanceRecord?)null));
            var record = new AttendanceRecord(Guid.NewGuid(), eventId, registrationId, studentId, now);
            records.Add(record.Id, record);
            return Task.FromResult((CheckInWriteResult.Created, (AttendanceRecord?)record));
        }
    }
    public Task<AttendanceRecord?> GetAsync(Guid id, CancellationToken ct)
    {
        lock (gate) return Task.FromResult(records.GetValueOrDefault(id));
    }
}
