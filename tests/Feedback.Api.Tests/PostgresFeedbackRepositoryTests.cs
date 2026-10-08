using Feedback.Api.Application;
using Feedback.Api.Infrastructure;
using Npgsql;
using NpgsqlTypes;

namespace Feedback.Api.Tests;

[CollectionDefinition("PostgreSQL", DisableParallelization = true)]
public sealed class PostgreSqlCollection;

public sealed class PostgreSqlFactAttribute : FactAttribute
{
    public PostgreSqlFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("FEEDBACK_TEST_ADMIN_CONNECTION")) ||
            string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("FEEDBACK_TEST_READER_CONNECTION")))
        {
            Skip = "Dedicated PostgreSQL test connections are not configured; see database/feedback/README.md.";
        }
    }
}

[Collection("PostgreSQL")]
[Trait("Category", "PostgreSQL")]
public sealed class PostgresFeedbackRepositoryTests
{
    [PostgreSqlFact]
    public async Task Repository_ReadsOnlyRequestedEventAndMapsPersistedFields()
    {
        await using var database = await TestDatabase.CreateAsync();
        var id = Guid.NewGuid();
        var attendanceId = Guid.NewGuid();
        var timestamp = new DateTimeOffset(2026, 10, 8, 12, 30, 0, TimeSpan.Zero);
        var comment = "It's useful; SELECT 'this is just text';";
        await database.InsertAsync(database.EventA, 5, comment, id, attendanceId, timestamp);
        await database.InsertAsync(database.EventA, 5);
        await database.InsertAsync(database.EventA, 3);
        await database.InsertAsync(database.EventB, 1);

        var repository = new PostgresFeedbackRepository(database.Reader);
        var rows = await repository.ListForEventAsync(database.EventA, CancellationToken.None);
        Assert.Equal(3, rows.Count);
        Assert.All(rows, row => Assert.Equal(database.EventA, row.EventId));
        var saved = Assert.Single(rows, row => row.Id == id);
        Assert.Equal(attendanceId, saved.AttendanceId);
        Assert.Equal(comment, saved.Comment);
        Assert.Equal(timestamp, saved.SubmittedAt);
        Assert.Equal(TimeSpan.Zero, saved.SubmittedAt.Offset);
        Assert.Equal(2, rows.Count(row => row.Comment is null));

        var service = new FeedbackSummaryService(repository);
        var summary = await service.GetSummaryAsync(database.EventA);
        Assert.Equal(3, summary.ResponseCount);
        Assert.Equal(2, summary.RatingCounts["5"]);
        Assert.Equal(1, summary.RatingCounts["3"]);
        Assert.Equal(0, summary.RatingCounts["1"]);
        Assert.Equal(3, summary.RatingCounts.Values.Sum());
        Assert.NotNull(summary.AverageRating);
        Assert.InRange(Math.Abs(summary.AverageRating.Value - 13d / 3), 0, 1e-12);
        Assert.Single(await repository.ListForEventAsync(database.EventB, CancellationToken.None));
        var empty = await service.GetSummaryAsync(Guid.NewGuid());
        Assert.Equal(0, empty.ResponseCount);
        Assert.Null(empty.AverageRating);
        Assert.Equal(5, empty.RatingCounts.Count);
        Assert.All(empty.RatingCounts.Values, count => Assert.Equal(0, count));
    }

    [PostgreSqlFact]
    public async Task Schema_EnforcesRatingCommentUniquenessAndRequiredFields()
    {
        await using var database = await TestDatabase.CreateAsync();
        var id = Guid.NewGuid();
        var attendanceId = Guid.NewGuid();
        await database.InsertAsync(database.EventA, 1, new string('a', 1000), id, attendanceId);
        await database.InsertAsync(database.EventA, 5, null);
        await ExpectSqlState(PostgresErrorCodes.CheckViolation, () => database.InsertAsync(database.EventA, 0));
        await ExpectSqlState(PostgresErrorCodes.CheckViolation, () => database.InsertAsync(database.EventA, 6));
        await ExpectSqlState(PostgresErrorCodes.CheckViolation, () => database.InsertAsync(database.EventA, 3, new string('a', 1001)));
        await ExpectSqlState(PostgresErrorCodes.UniqueViolation, () => database.InsertAsync(database.EventA, 3, id: id));
        await ExpectSqlState(PostgresErrorCodes.UniqueViolation, () => database.InsertAsync(database.EventB, 3, attendanceId: attendanceId));
        await ExpectSqlState(PostgresErrorCodes.CheckViolation, () => database.InsertAsync(Guid.Empty, 3));
        await ExpectSqlState(PostgresErrorCodes.CheckViolation, () => database.InsertAsync(database.EventA, 3, attendanceId: Guid.Empty));

        foreach (var column in new[] { "id", "event_id", "attendance_id", "rating", "submitted_at" })
        {
            // Column names come exclusively from this fixed test list, never from user input.
            await ExpectSqlState(PostgresErrorCodes.NotNullViolation, async () =>
            {
                await using var command = database.Admin.CreateCommand($"UPDATE feedback.submission SET {column} = NULL WHERE id = $1");
                command.Parameters.AddWithValue(id);
                await command.ExecuteNonQueryAsync();
            });
        }
    }

    [PostgreSqlFact]
    public async Task Reader_HasReadOnlyPrivilegesAndValidatedTlsConnection()
    {
        await using var database = await TestDatabase.CreateAsync();
        await database.InsertAsync(database.EventA, 4);
        await using var connection = await database.Reader.OpenConnectionAsync();
        await using var command = new NpgsqlCommand("""
            SELECT has_schema_privilege(current_user, 'feedback', 'USAGE'),
                   has_schema_privilege(current_user, 'feedback', 'CREATE'),
                   has_table_privilege(current_user, 'feedback.submission', 'SELECT'),
                   has_table_privilege(current_user, 'feedback.submission', 'INSERT,UPDATE,DELETE,TRUNCATE,REFERENCES,TRIGGER'),
                   (SELECT ssl FROM pg_stat_ssl WHERE pid = pg_backend_pid()),
                   (SELECT rolsuper OR rolcreatedb OR rolcreaterole OR rolbypassrls FROM pg_roles WHERE rolname = current_user)
            """, connection);
        await using (var result = await command.ExecuteReaderAsync())
        {
            Assert.True(await result.ReadAsync());
            Assert.True(result.GetBoolean(0));
            Assert.False(result.GetBoolean(1));
            Assert.True(result.GetBoolean(2));
            Assert.False(result.GetBoolean(3));
            Assert.True(result.GetBoolean(4));
            Assert.False(result.GetBoolean(5));
        }

        await ExpectSqlState(PostgresErrorCodes.InsufficientPrivilege, async () =>
        {
            await using var write = connection.CreateCommand();
            write.CommandText = "DELETE FROM feedback.submission WHERE event_id = $1";
            write.Parameters.AddWithValue(database.EventA);
            await write.ExecuteNonQueryAsync();
        });
        Assert.Single(await new PostgresFeedbackRepository(database.Reader)
            .ListForEventAsync(database.EventA, CancellationToken.None));
    }

    [PostgreSqlFact]
    public async Task SchemaSetup_IsRepeatableAndProvidesEventIndexWithoutForeignKeys()
    {
        await using var database = await TestDatabase.CreateAsync();
        await database.ApplySchemaAsync();
        await using var command = database.Admin.CreateCommand("""
            SELECT EXISTS (
                SELECT 1 FROM pg_indexes WHERE schemaname = 'feedback'
                AND tablename = 'submission' AND indexname = 'ix_submission_event_id'
                AND indexdef LIKE '%(event_id)%'),
                NOT EXISTS (SELECT 1 FROM pg_constraint
                WHERE conrelid = 'feedback.submission'::regclass AND contype = 'f')
            """);
        await using var reader = await command.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());
        Assert.True(reader.GetBoolean(0));
        Assert.True(reader.GetBoolean(1));
    }

    private static async Task ExpectSqlState(string expected, Func<Task> action)
    {
        var exception = await Assert.ThrowsAsync<PostgresException>(action);
        Assert.Equal(expected, exception.SqlState);
    }

    private sealed class TestDatabase : IAsyncDisposable
    {
        public NpgsqlDataSource Admin { get; }
        public NpgsqlDataSource Reader { get; }
        public Guid EventA { get; } = Guid.NewGuid();
        public Guid EventB { get; } = Guid.NewGuid();

        private TestDatabase(string admin, string reader)
        {
            Admin = FeedbackDataSource.Create(admin);
            Reader = FeedbackDataSource.Create(reader);
        }

        public static async Task<TestDatabase> CreateAsync()
        {
            var admin = Environment.GetEnvironmentVariable("FEEDBACK_TEST_ADMIN_CONNECTION")!;
            var reader = Environment.GetEnvironmentVariable("FEEDBACK_TEST_READER_CONNECTION")!;
            var adminSettings = new NpgsqlConnectionStringBuilder(admin);
            var readerSettings = new NpgsqlConnectionStringBuilder(reader);
            if (adminSettings.Database is not { } name ||
                !(name == "feedback_test" || name.StartsWith("feedback_test_", StringComparison.Ordinal)) ||
                adminSettings.Database != readerSettings.Database || adminSettings.Host != readerSettings.Host ||
                adminSettings.Port != readerSettings.Port || adminSettings.Username == readerSettings.Username)
            {
                throw new InvalidOperationException("Tests require separate owner/reader logins on the same dedicated feedback_test or feedback_test_* database.");
            }

            var database = new TestDatabase(admin, reader);
            try
            {
                // Verify actual destinations before any DDL or data mutation (including cleanup).
                foreach (var source in new[] { database.Admin, database.Reader })
                {
                    await using var command = source.CreateCommand("SELECT current_database()");
                    Assert.Equal(name, (string?)await command.ExecuteScalarAsync());
                }
                await database.ApplySchemaAsync();
                return database;
            }
            catch
            {
                await database.Reader.DisposeAsync();
                await database.Admin.DisposeAsync();
                throw;
            }
        }

        public async Task ApplySchemaAsync()
        {
            var sql = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "Database", "schema.sql"));
            await using var command = Admin.CreateCommand(sql);
            await command.ExecuteNonQueryAsync();
        }

        public async Task InsertAsync(Guid eventId, int rating, string? comment = null,
            Guid? id = null, Guid? attendanceId = null, DateTimeOffset? submittedAt = null)
        {
            await using var command = Admin.CreateCommand("""
                INSERT INTO feedback.submission (id, event_id, attendance_id, rating, comment, submitted_at)
                VALUES ($1, $2, $3, $4, $5, $6)
                """);
            command.Parameters.AddWithValue(id ?? Guid.NewGuid());
            command.Parameters.AddWithValue(eventId);
            command.Parameters.AddWithValue(attendanceId ?? Guid.NewGuid());
            command.Parameters.AddWithValue(rating);
            command.Parameters.AddWithValue(NpgsqlDbType.Text, (object?)comment ?? DBNull.Value);
            command.Parameters.AddWithValue(submittedAt ?? DateTimeOffset.UtcNow);
            await command.ExecuteNonQueryAsync();
        }

        public async ValueTask DisposeAsync()
        {
            try
            {
                // Delete only this test's random event IDs; never truncate or drop shared objects.
                await using var command = Admin.CreateCommand("DELETE FROM feedback.submission WHERE event_id = $1 OR event_id = $2");
                command.Parameters.AddWithValue(EventA);
                command.Parameters.AddWithValue(EventB);
                await command.ExecuteNonQueryAsync();
            }
            finally
            {
                await Reader.DisposeAsync();
                await Admin.DisposeAsync();
            }
        }
    }
}
