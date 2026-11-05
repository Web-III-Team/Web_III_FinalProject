using Clubs.Api.Contracts;
using Clubs.Data.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;

namespace Clubs.Api;

/// <summary>HTTP host for the Clubs service.</summary>
public partial class Program
{
    /// <summary>Starts the independently runnable service.</summary>
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // Configure lazily: liveness does not require a database connection.
        builder.Services.AddDbContext<ClubsDbContext>(options =>
        {
            var connectionString = builder.Configuration.GetConnectionString("ClubsDb");
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    "ConnectionStrings:ClubsDb is required before resolving Clubs persistence.");
            }

            options.UseNpgsql(connectionString,
                postgres => postgres.MigrationsHistoryTable("__EFMigrationsHistory", "clubs"));
        });
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen(options => options.SwaggerDoc("v1", new OpenApiInfo
        {
            Title = "Clubs API",
            Version = "v1",
            Description = "Foundation checkpoint: liveness only. Business endpoints are not implemented."
        }));

        var app = builder.Build();
        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI(options =>
                options.SwaggerEndpoint("/swagger/v1/swagger.json", "Clubs API v1"));
        }

        app.MapGet("/health", () => TypedResults.Ok(new HealthResponse("Clubs", "ok")))
            .AllowAnonymous()
            .WithName("GetClubsHealth")
            .WithSummary("Reports host liveness without checking database or dependency readiness.");

        app.Run();
    }
}
