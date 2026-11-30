using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Profile.Data.Context;
using Profile.Domain.Entities;

namespace Profile.Data.Repositories;

/// <summary>PostgreSQL-backed profile repository.</summary>
public sealed class EfProfileRepository(ProfileDbContext db) : IProfileRepository
{
    /// <inheritdoc />
    public async Task<UserProfile?> GetAsync(Guid userId, CancellationToken ct)
    {
        try { return await db.Profiles.SingleOrDefaultAsync(p => p.UserId == userId, ct); }
        catch (Exception e) when (IsUnavailable(e))
        { throw new ProfileRepositoryUnavailableException("Profile storage is unavailable.", e); }
    }

    /// <inheritdoc />
    public async Task SaveAsync(UserProfile profile, CancellationToken ct)
    {
        try
        {
            if (db.Entry(profile).State == EntityState.Detached)
            {
                var exists = await db.Profiles.AnyAsync(p => p.UserId == profile.UserId, ct);
                if (exists) db.Profiles.Update(profile); else db.Profiles.Add(profile);
            }
            await db.SaveChangesAsync(ct);
        }
        catch (Exception e) when (IsUnavailable(e))
        { throw new ProfileRepositoryUnavailableException("Profile storage is unavailable.", e); }
    }

    private static bool IsUnavailable(Exception e) =>
        e is DbException or DbUpdateException or TimeoutException or InvalidOperationException;
}
