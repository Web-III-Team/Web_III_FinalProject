using Events.Api.Contracts;
using Events.Data.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;

namespace Events.Api;

/// <summary>HTTP host for the Events service.</summary>
public partial class Program
{
    /// <summary>Starts the independently runnable service.</summary>
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // Configure lazily: liveness does not require a database connection.
        builder.Services.AddDbContext<EventsDbContext>(options =>
        {
            var connectionString = builder.Configuration.GetConnectionString("EventsDb");
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    "ConnectionStrings:EventsDb is required before resolving Events persistence.");
            }

            options.UseNpgsql(connectionString,
                postgres => postgres.MigrationsHistoryTable("__EFMigrationsHistory", "events"));
        });
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen(options => options.SwaggerDoc("v1", new OpenApiInfo
        {
            Title = "Events API",
            Version = "v1",
            Description = "Foundation checkpoint: liveness only. Business endpoints are not implemented."
        }));

        var app = builder.Build();
        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI(options =>
                options.SwaggerEndpoint("/swagger/v1/swagger.json", "Events API v1"));
        }

        app.MapGet("/health", () => TypedResults.Ok(new HealthResponse("Events", "ok")))
            .AllowAnonymous()
            .WithName("GetEventsHealth")
            .WithSummary("Reports host liveness without checking database or dependency readiness.");

        app.Run();
    }
}
