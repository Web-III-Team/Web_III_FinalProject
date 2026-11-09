using Attendance.Domain.Entities;

namespace Attendance.Domain.Services;

public interface ICheckInSessionRepository
{
    Task<CheckInSession?> GetAsync(Guid eventId, CancellationToken ct);
    Task<bool> TryAddAsync(CheckInSession session, CancellationToken ct);
    Task<CheckInSession?> CloseAsync(Guid eventId, DateTimeOffset now, CancellationToken ct);
}
