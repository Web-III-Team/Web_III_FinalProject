using Events.Api.Contracts;
using Events.Api.Security;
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
        builder.Services.AddApiSecurity();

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
        builder.Services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "Events API",
                Version = "v1",
                Description = "Local security checkpoint: liveness and policy checks. Business endpoints are not implemented."
            });
            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "Access token issued by the configured identity provider."
            });
            options.DocumentFilter<BearerDocumentFilter>();
        });

        var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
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

        // All service operations explicitly declare their public/protected classification.
        // Both policies require a nonblank validated sub before either handler executes.
        app.MapGet("/access", (System.Security.Claims.ClaimsPrincipal actor) =>
                TypedResults.Ok(new AccessResponse("Events", actor.FindFirst("sub")!.Value, "EventsRead")))
            .RequireAuthorization("EventsRead")
            .WithName("CheckEventsReadAccess")
            .WithSummary("Checks read permission without querying or changing business data.");

        app.MapPost("/access", (System.Security.Claims.ClaimsPrincipal actor) =>
                TypedResults.Ok(new AccessResponse("Events", actor.FindFirst("sub")!.Value, "EventsWrite")))
            .RequireAuthorization("EventsWrite")
            .WithName("CheckEventsWriteAccess")
            .WithSummary("Checks event write permission without changing business data.");

        app.Run();
    }
}
