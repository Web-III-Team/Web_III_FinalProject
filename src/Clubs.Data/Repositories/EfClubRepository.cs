using Clubs.Data.Configurations;
using Clubs.Data.Context;
using Clubs.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Clubs.Data.Repositories;

/// <summary>Persists Club Registry data using its owned EF Core context.</summary>
public sealed class EfClubRepository(ClubsDbContext context) : IClubRepository
{
    /// <inheritdoc />
    public async Task<Club?> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            return await context.Clubs.AsNoTracking()
                .SingleOrDefaultAsync(club => club.Id == id, cancellationToken);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested && IsUnavailable(exception))
        {
            throw new ClubStorageUnavailableException("Club storage is temporarily unavailable.", exception);
        }
    }

    /// <inheritdoc />
    public async Task<bool> TryAddAsync(Club club, CancellationToken cancellationToken)
    {
        context.Clubs.Add(club);
        try
        {
            await context.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: ClubConfiguration.NormalizedNameIndex })
        {
            context.Entry(club).State = EntityState.Detached;
            return false;
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested && IsUnavailable(exception))
        {
            throw new ClubStorageUnavailableException("Club storage is temporarily unavailable.", exception);
        }
    }

    private static bool IsUnavailable(Exception exception) => exception switch
    {
        NpgsqlException npgsql => npgsql.IsTransient,
        TimeoutException => true,
        DbUpdateException { InnerException: { } inner } => IsUnavailable(inner),
        _ => false
    };
}
