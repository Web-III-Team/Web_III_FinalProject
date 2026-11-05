using Attendance.Data.Repositories;
using Attendance.Domain.Entities;
using Attendance.Domain.Services;

namespace Attendance.IntegrationTests;

public sealed class AttendanceRecordRepositoryTests
{
    [Fact]
    public async Task ConcurrentCheckInsForOneRegistrationCreateOnlyOneRecord()
    {
        var sessions = new InMemoryCheckInSessionRepository();
        var eventId = Guid.NewGuid();
        var registrationId = Guid.NewGuid();
        await sessions.TryAddAsync(new CheckInSession(eventId, DateTimeOffset.UtcNow), default);
        var records = new InMemoryAttendanceRecordRepository(sessions);
        var calls = Enumerable.Range(0, 20).Select(_ =>
            records.TryAddAsync(eventId, registrationId, Guid.NewGuid(), DateTimeOffset.UtcNow, default));
        var results = await Task.WhenAll(calls);
        Assert.Single(results, x => x.Result == CheckInWriteResult.Created);
        Assert.Equal(19, results.Count(x => x.Result == CheckInWriteResult.Duplicate));
    }
    [Fact]
    public async Task ClosedSessionRejectsCheckIn()
    {
        var sessions = new InMemoryCheckInSessionRepository();
        var eventId = Guid.NewGuid();
        await sessions.TryAddAsync(new CheckInSession(eventId, DateTimeOffset.UtcNow), default);
        await sessions.CloseAsync(eventId, DateTimeOffset.UtcNow, default);
        var records = new InMemoryAttendanceRecordRepository(sessions);
        Assert.Equal(CheckInWriteResult.SessionClosed,
            (await records.TryAddAsync(eventId, Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UtcNow, default)).Result);
    }
}
