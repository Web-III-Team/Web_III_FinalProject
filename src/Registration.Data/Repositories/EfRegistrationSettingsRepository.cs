using Microsoft.EntityFrameworkCore;
using Registration.Data.Context;
using Registration.Domain.Entities;
using Registration.Domain.Services;

namespace Registration.Data.Repositories;

public sealed class EfRegistrationSettingsRepository(RegistrationDbContext db) : IRegistrationSettingsRepository
{
    public Task<RegistrationSettings?> GetAsync(Guid eventId, CancellationToken ct) =>
        db.Set<RegistrationSettings>().AsNoTracking().FirstOrDefaultAsync(x => x.EventId == eventId, ct);

    public async Task<bool> TryAddAsync(RegistrationSettings settings, CancellationToken ct)
    {
        if (await db.Set<RegistrationSettings>().AnyAsync(x => x.EventId == settings.EventId, ct)) return false;
        db.Set<RegistrationSettings>().Add(settings);
        try { await db.SaveChangesAsync(ct); return true; }
        catch (DbUpdateException)
        {
            db.Entry(settings).State = EntityState.Detached;
            if (await db.Set<RegistrationSettings>().AnyAsync(x => x.EventId == settings.EventId, ct)) return false;
            throw;
        }
    }
}

