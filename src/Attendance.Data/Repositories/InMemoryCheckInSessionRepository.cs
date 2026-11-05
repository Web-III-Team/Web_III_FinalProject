using Attendance.Domain.Entities;
using Attendance.Domain.Services;

namespace Attendance.Data.Repositories;

public sealed class InMemoryCheckInSessionRepository : ICheckInSessionRepository
{
    private readonly object gate = new();
    private readonly Dictionary<Guid, CheckInSession> sessions = new();
    public Task<CheckInSession?> GetAsync(Guid eventId, CancellationToken ct)
    {
        lock (gate) return Task.FromResult(sessions.GetValueOrDefault(eventId));
    }
    public Task<bool> TryAddAsync(CheckInSession session, CancellationToken ct)
    {
        lock (gate) return Task.FromResult(sessions.TryAdd(session.EventId, session));
    }
    public Task<CheckInSession?> CloseAsync(Guid eventId, DateTimeOffset now, CancellationToken ct)
    {
        lock (gate)
        {
            var session = sessions.GetValueOrDefault(eventId);
            session?.Close(now);
            return Task.FromResult(session);
        }
    }
}
