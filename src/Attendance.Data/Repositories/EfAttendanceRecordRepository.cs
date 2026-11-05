using System.Data;
using Attendance.Data.Context;
using Attendance.Domain.Entities;
using Attendance.Domain.Services;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Attendance.Data.Repositories;

public sealed class EfAttendanceRecordRepository(AttendanceDbContext db) : IAttendanceRecordRepository
{
    public async Task<(CheckInWriteResult Result, AttendanceRecord? Record)> TryAddAsync(
        Guid eventId, Guid registrationId, Guid studentId, DateTimeOffset now, CancellationToken ct)
    {
        for (var attempt = 0; attempt < 3; attempt++)
        {
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            try
            {
                var session = await db.Set<CheckInSession>().SingleOrDefaultAsync(x => x.EventId == eventId, ct);
                if (session is null) return (CheckInWriteResult.SessionMissing, null);
                if (session.ClosedAt is not null) return (CheckInWriteResult.SessionClosed, null);
                if (await db.Set<AttendanceRecord>().AnyAsync(x => x.RegistrationId == registrationId, ct))
                    return (CheckInWriteResult.Duplicate, null);
                var record = new AttendanceRecord(Guid.NewGuid(), eventId, registrationId, studentId, now);
                db.Set<AttendanceRecord>().Add(record);
                await db.SaveChangesAsync(ct);
                await transaction.CommitAsync(ct);
                return (CheckInWriteResult.Created, record);
            }
            catch (Exception e) when (e is PostgresException p && p.SqlState == PostgresErrorCodes.SerializationFailure ||
                e is DbUpdateException { InnerException: PostgresException inner } && inner.SqlState == PostgresErrorCodes.SerializationFailure)
            {
                await transaction.RollbackAsync(ct);
                db.ChangeTracker.Clear();
                if (attempt == 2) throw;
            }
            catch (DbUpdateException e) when (e.InnerException is PostgresException p && p.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                await transaction.RollbackAsync(ct);
                db.ChangeTracker.Clear();
                return (CheckInWriteResult.Duplicate, null);
            }
        }
        throw new InvalidOperationException("Check-in could not be committed.");
    }
    public Task<AttendanceRecord?> GetAsync(Guid id, CancellationToken ct) =>
        db.Set<AttendanceRecord>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
}
