using Events.Api.Contracts;
using Events.Api.Security;
using Events.Api.Application;
using Events.Api.Endpoints;
using Events.Api.Integration;
using Events.Data.Context;
using Events.Data.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using Npgsql;

namespace Events.Api;

/// <summary>HTTP host for the Events service.</summary>
public partial class Program
{
    /// <summary>Starts the independently runnable service.</summary>
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.AddServiceDefaults();
        builder.Services.AddApiSecurity();
        // Browser access for the Clubs & Events client. Nothing is allowed unless Cors:AllowedOrigins lists the
        // client's origin; only the methods and headers that client sends are permitted.
        builder.Services.AddCors();
        builder.Services.AddOptions<Microsoft.AspNetCore.Cors.Infrastructure.CorsOptions>()
            .Configure<IConfiguration>((options, configuration) =>
            {
                var origins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
                options.AddDefaultPolicy(policy => policy.WithOrigins(origins)
                    .WithMethods("GET", "POST", "PUT").WithHeaders("Authorization", "Content-Type"));
            });
        builder.Services.AddScoped<IEventRepository>(services =>
        {
            var connection = services.GetRequiredService<IConfiguration>().GetConnectionString("EventsDb");
            if (string.IsNullOrWhiteSpace(connection))
                throw new EventStorageUnavailableException("Events persistence is not configured.");
            NpgsqlConnectionStringBuilder settings;
            try { settings = new NpgsqlConnectionStringBuilder(connection); }
            catch (ArgumentException) { throw new EventStorageUnavailableException("Events persistence configuration is invalid."); }
            var environment = services.GetRequiredService<IHostEnvironment>();
            if (!environment.IsDevelopment() && !environment.IsEnvironment("Testing") && settings.SslMode != SslMode.VerifyFull)
                throw new EventStorageUnavailableException("Events persistence requires validated TLS.");
            return new EfEventRepository(services.GetRequiredService<EventsDbContext>());
        });
        builder.Services.AddScoped<Func<IEventRepository>>(services => () => services.GetRequiredService<IEventRepository>());
        builder.Services.AddScoped<EventService>();
        builder.Services.AddHttpClient<IClubEligibilityClient, HttpClubEligibilityClient>(client =>
            {
                client.Timeout = TimeSpan.FromSeconds(10);
                client.MaxResponseContentBufferSize = 64 * 1024;
            })
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });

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
                Description = "Event Planning drafts, publication and cancellation with ownership, revision checks and protected Club Registry integration."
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
        app.MapDefaultEndpoints();
        app.UseCors();
        app.UseAuthentication();
        app.UseAuthorization();
        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI(options =>
                options.SwaggerEndpoint("/swagger/v1/swagger.json", "Events API v1"));
        }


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

        app.MapEventEndpoints();
        app.Run();
    }
}
