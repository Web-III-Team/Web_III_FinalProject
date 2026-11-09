using System.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Registration.Data.Context;
using Registration.Domain.Entities;
using Registration.Domain.Services;

namespace Registration.Data.Repositories;

public sealed class EfEventRegistrationRepository(RegistrationDbContext db) : IEventRegistrationRepository
{
    public async Task<(RegistrationWriteResult Result, EventRegistration? Registration)> TryRegisterAsync(
        Guid eventId, Guid studentId, DateTimeOffset now, CancellationToken ct)
    {
        for (var attempt = 0; attempt < 3; attempt++)
        {
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            try
            {
                var settings = await db.Set<RegistrationSettings>().SingleOrDefaultAsync(x => x.EventId == eventId, ct);
                if (settings is null) return (RegistrationWriteResult.SettingsMissing, null);
                if (await db.Set<EventRegistration>().AnyAsync(x => x.EventId == eventId && x.StudentId == studentId && x.CancelledAt == null, ct))
                    return (RegistrationWriteResult.Duplicate, null);
                if (!settings.IsOpen(now)) return (RegistrationWriteResult.NotOpen, null);
                if (!settings.TryReserve(now)) return (RegistrationWriteResult.Full, null);
                var registration = new EventRegistration(Guid.NewGuid(), eventId, studentId, now);
                db.Set<EventRegistration>().Add(registration);
                await db.SaveChangesAsync(ct);
                await transaction.CommitAsync(ct);
                return (RegistrationWriteResult.Created, registration);
            }
            catch (Exception e) when (IsRetryable(e))
            {
                await transaction.RollbackAsync(ct);
                db.ChangeTracker.Clear();
                if (attempt == 2) throw;
            }
            catch (DbUpdateException e) when (e.InnerException is PostgresException p &&
                p.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                await transaction.RollbackAsync(ct);
                db.ChangeTracker.Clear();
                return (RegistrationWriteResult.Duplicate, null);
            }
        }
        throw new InvalidOperationException("Registration could not be committed.");
    }
    public Task<EventRegistration?> GetAsync(Guid id, CancellationToken ct) =>
        db.Set<EventRegistration>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
    public async Task<(bool Found, bool Changed, EventRegistration? Registration)> CancelAsync(
        Guid id, Guid studentId, DateTimeOffset now, CancellationToken ct)
    {
        for (var attempt = 0; attempt < 3; attempt++)
        {
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            try
            {
                var registration = await db.Set<EventRegistration>().SingleOrDefaultAsync(x => x.Id == id && x.StudentId == studentId, ct);
                if (registration is null) return (false, false, null);
                if (!registration.Cancel(now)) return (true, false, registration);
                var settings = await db.Set<RegistrationSettings>().SingleAsync(x => x.EventId == registration.EventId, ct);
                settings.Release();
                await db.SaveChangesAsync(ct);
                await transaction.CommitAsync(ct);
                return (true, true, registration);
            }
            catch (Exception e) when (IsRetryable(e))
            {
                await transaction.RollbackAsync(ct);
                db.ChangeTracker.Clear();
                if (attempt == 2) throw;
            }
        }
        throw new InvalidOperationException("Cancellation could not be committed.");
    }
    private static bool IsRetryable(Exception e) =>
        e is PostgresException p && p.SqlState == PostgresErrorCodes.SerializationFailure ||
        e is DbUpdateException { InnerException: PostgresException inner } &&
            inner.SqlState == PostgresErrorCodes.SerializationFailure;
}

