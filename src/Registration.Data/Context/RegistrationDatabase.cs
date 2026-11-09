using Microsoft.EntityFrameworkCore;

namespace Registration.Data.Context;

public static class RegistrationDatabase
{
    public static void Configure(DbContextOptionsBuilder options, string? connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Configure ConnectionStrings__Registration before using Registration persistence.");
        }

        options.UseNpgsql(connectionString, postgres =>
            postgres.MigrationsHistoryTable("__EFMigrationsHistory", RegistrationDbContext.Schema));
    }
}
