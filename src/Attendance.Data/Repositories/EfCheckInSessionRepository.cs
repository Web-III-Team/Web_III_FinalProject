using Attendance.Data.Context;
using Attendance.Domain.Entities;
using Attendance.Domain.Services;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Attendance.Data.Repositories;

public sealed class EfCheckInSessionRepository(AttendanceDbContext db) : ICheckInSessionRepository
{
    public Task<CheckInSession?> GetAsync(Guid eventId, CancellationToken ct) =>
        db.Set<CheckInSession>().AsNoTracking().SingleOrDefaultAsync(x => x.EventId == eventId, ct);
    public async Task<bool> TryAddAsync(CheckInSession session, CancellationToken ct)
    {
        db.Set<CheckInSession>().Add(session);
        try { await db.SaveChangesAsync(ct); return true; }
        catch (DbUpdateException e) when (e.InnerException is PostgresException p && p.SqlState == PostgresErrorCodes.UniqueViolation)
        { db.ChangeTracker.Clear(); return false; }
    }
    public async Task<CheckInSession?> CloseAsync(Guid eventId, DateTimeOffset now, CancellationToken ct)
    {
        var session = await db.Set<CheckInSession>().SingleOrDefaultAsync(x => x.EventId == eventId, ct);
        if (session is null) return null;
        if (session.Close(now)) await db.SaveChangesAsync(ct);
        return session;
    }
}
