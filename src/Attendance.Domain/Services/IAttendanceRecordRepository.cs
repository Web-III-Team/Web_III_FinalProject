using Attendance.Domain.Entities;

namespace Attendance.Domain.Services;

public enum CheckInWriteResult { Created, Duplicate, SessionMissing, SessionClosed }
public interface IAttendanceRecordRepository
{
    Task<(CheckInWriteResult Result, AttendanceRecord? Record)> TryAddAsync(
        Guid eventId, Guid registrationId, Guid studentId, DateTimeOffset now, CancellationToken ct);
    Task<AttendanceRecord?> GetAsync(Guid id, CancellationToken ct);
}
