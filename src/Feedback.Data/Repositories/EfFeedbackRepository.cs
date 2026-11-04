using Feedback.Data.Context;
using Feedback.Domain.Entities;
using Feedback.Domain.Services;
using Microsoft.EntityFrameworkCore;

namespace Feedback.Data.Repositories;

public sealed class EfFeedbackRepository : IFeedbackRepository
{
    private readonly FeedbackDbContext _db;

    public EfFeedbackRepository(FeedbackDbContext db) => _db = db;

    public async Task<FeedbackSubmission?> GetAsync(Guid id, CancellationToken ct)
        => await _db.FeedbackSubmissions.AsNoTracking()
                    .FirstOrDefaultAsync(f => f.Id == id, ct);

    public async Task<IReadOnlyList<FeedbackSubmission>> ListForEventAsync(Guid eventId, CancellationToken ct)
        => await _db.FeedbackSubmissions.AsNoTracking()
                    .Where(f => f.EventId == eventId)
                    .ToListAsync(ct);

    public async Task<bool> TryAddAsync(FeedbackSubmission feedback, CancellationToken ct)
    {
        var exists = await _db.FeedbackSubmissions
            .AnyAsync(f => f.AttendanceId == feedback.AttendanceId, ct);
        if (exists) return false;

        _db.FeedbackSubmissions.Add(feedback);
        await _db.SaveChangesAsync(ct);
        return true;
    }
}
