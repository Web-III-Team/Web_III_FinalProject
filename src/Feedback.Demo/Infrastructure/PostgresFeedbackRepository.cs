using Feedback.Api.Domain;
using Feedback.Api.Repositories;
using Npgsql;
using NpgsqlTypes;

namespace Feedback.Api.Infrastructure;

public sealed class PostgresFeedbackRepository(NpgsqlDataSource dataSource) : IFeedbackRepository
{
    public async Task<IReadOnlyList<FeedbackSubmission>> ListForEventAsync(
        Guid eventId, CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand("""
            SELECT id, event_id, attendance_id, rating, comment, submitted_at
            FROM feedback.submission
            WHERE event_id = $1
            ORDER BY submitted_at, id
            """);
        command.Parameters.Add(new NpgsqlParameter<Guid> { NpgsqlDbType = NpgsqlDbType.Uuid, TypedValue = eventId });
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var submissions = new List<FeedbackSubmission>();
        while (await reader.ReadAsync(cancellationToken))
        {
            submissions.Add(new FeedbackSubmission(
                reader.GetGuid(0), reader.GetGuid(1), reader.GetGuid(2), reader.GetInt32(3),
                reader.IsDBNull(4) ? null : reader.GetString(4), reader.GetFieldValue<DateTimeOffset>(5)));
        }

        return submissions;
    }
}
