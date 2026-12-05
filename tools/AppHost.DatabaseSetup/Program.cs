using Attendance.Data.Context;
using Clubs.Data.Context;
using Events.Data.Context;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Registration.Data.Context;

// Validate every destination before making changes. This program only initializes
// the seven local database resources created by the development AppHost.
ValidateConnection("ClubsDb", "clubs");
ValidateConnection("EventsDb", "events");
ValidateConnection("Registration", "registration");
ValidateConnection("Attendance", "attendance");
var venues = ValidateConnection("VenuesDb", "venues");
var feedback = ValidateConnection("FeedbackDb", "feedback");
var profile = ValidateConnection("ProfileDb", "profile");

await Migrate("Clubs", new ClubsDbContextFactory().CreateDbContext([]));
await Migrate("Events", new EventsDbContextFactory().CreateDbContext([]));
await Migrate("Registration", new RegistrationDbContextFactory().CreateDbContext([]));
await Migrate("Attendance", new AttendanceDbContextFactory().CreateDbContext([]));
await ApplySql("venues", venues);
await ApplySql("feedback", feedback);
await ApplySql("profile", profile);

static string ValidateConnection(string name, string database)
{
    var value = Environment.GetEnvironmentVariable($"ConnectionStrings__{name}");
    if (string.IsNullOrWhiteSpace(value))
    {
        throw new InvalidOperationException($"Missing the local AppHost connection for {name}.");
    }

    var settings = new NpgsqlConnectionStringBuilder(value);
    if (settings.Host is not ("localhost" or "127.0.0.1" or "::1") || settings.Database != database)
    {
        throw new InvalidOperationException($"Database setup requires the local Aspire database for {name}.");
    }

    return value;
}

static async Task Migrate(string name, DbContext context)
{
    await using (context)
    {
        await context.Database.MigrateAsync();
    }

    Console.WriteLine($"{name} migrations applied.");
}

static async Task ApplySql(string database, string connectionString)
{
    var sql = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "Sql", $"{database}.sql"));
    await using var connection = new NpgsqlConnection(connectionString);
    await connection.OpenAsync();
    await using var transaction = await connection.BeginTransactionAsync();
    await using var command = new NpgsqlCommand(sql, connection, transaction);
    await command.ExecuteNonQueryAsync();
    await transaction.CommitAsync();
    Console.WriteLine($"{database} database initialized.");
}
