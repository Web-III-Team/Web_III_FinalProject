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

    /// <inheritdoc />
    public async Task<OrganizerWriteResult> TryAddOrganizerAsync(ClubOrganizer assignment, CancellationToken cancellationToken)
    {
        context.ClubOrganizers.Add(assignment);
        try
        {
            await context.SaveChangesAsync(cancellationToken);
            return OrganizerWriteResult.Added;
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: ClubOrganizerConfiguration.PrimaryKey })
        {
            context.Entry(assignment).State = EntityState.Detached;
            return OrganizerWriteResult.Duplicate;
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.ForeignKeyViolation, ConstraintName: ClubOrganizerConfiguration.ClubForeignKey })
        {
            context.Entry(assignment).State = EntityState.Detached;
            return OrganizerWriteResult.ClubNotFound;
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested && IsUnavailable(exception))
        {
            throw new ClubStorageUnavailableException("Club storage is temporarily unavailable.", exception);
        }
    }

    /// <inheritdoc />
    public async Task<Club?> SetActiveAsync(Guid clubId, bool isActive, CancellationToken cancellationToken)
    {
        try
        {
            var club = await context.Clubs.SingleOrDefaultAsync(item => item.Id == clubId, cancellationToken);
            if (club is null) return null;
            club.SetActive(isActive);
            await context.SaveChangesAsync(cancellationToken);
            return club;
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested && IsUnavailable(exception))
        {
            throw new ClubStorageUnavailableException("Club storage is temporarily unavailable.", exception);
        }
    }

    /// <inheritdoc />
    public async Task<ClubEligibility?> GetEligibilityAsync(Guid clubId, Guid organizerId, CancellationToken cancellationToken)
    {
        try
        {
            return await context.Clubs.AsNoTracking().Where(club => club.Id == clubId)
                .Select(club => new ClubEligibility(club.Id, organizerId, club.IsActive,
                    context.ClubOrganizers.Any(assignment => assignment.ClubId == club.Id && assignment.OrganizerId == organizerId)))
                .SingleOrDefaultAsync(cancellationToken);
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
