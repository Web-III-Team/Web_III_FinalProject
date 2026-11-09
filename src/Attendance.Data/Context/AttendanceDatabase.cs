using Microsoft.EntityFrameworkCore;

namespace Attendance.Data.Context;

public static class AttendanceDatabase
{
    public static void Configure(DbContextOptionsBuilder options, string? connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Configure ConnectionStrings__Attendance before using Attendance persistence.");
        }

        options.UseNpgsql(connectionString, postgres =>
            postgres.MigrationsHistoryTable("__EFMigrationsHistory", AttendanceDbContext.Schema));
    }
}
