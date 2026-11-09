using Feedback.Api.Contracts;
using Feedback.Api.Repositories;

namespace Feedback.Api.Application;

public sealed class FeedbackSummaryService(IFeedbackRepository repository)
{
    public async Task<FeedbackSummaryResponse> GetSummaryAsync(
        Guid eventId, CancellationToken cancellationToken = default)
    {
        var submissions = await repository.ListForEventAsync(eventId, cancellationToken);
        var counts = new int[5];
        long totalRating = 0;

        foreach (var submission in submissions)
        {
            if (submission.Rating is < 1 or > 5)
            {
                throw new InvalidOperationException("Stored feedback ratings must be between 1 and 5.");
            }

            counts[submission.Rating - 1]++;
            totalRating += submission.Rating;
        }

        var ratingCounts = new Dictionary<string, int>
        {
            ["1"] = counts[0],
            ["2"] = counts[1],
            ["3"] = counts[2],
            ["4"] = counts[3],
            ["5"] = counts[4]
        };

        return new FeedbackSummaryResponse(
            eventId,
            submissions.Count,
            submissions.Count == 0 ? null : (double)totalRating / submissions.Count,
            ratingCounts.AsReadOnly());
    }
}
