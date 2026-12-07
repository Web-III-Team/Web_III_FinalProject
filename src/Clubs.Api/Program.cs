using Clubs.Api.Contracts;
using Clubs.Api.Security;
using Clubs.Api.Application;
using Clubs.Api.Endpoints;
using Clubs.Data.Context;
using Clubs.Data.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using Npgsql;

namespace Clubs.Api;

/// <summary>HTTP host for the Clubs service.</summary>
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
                    .WithMethods("GET", "POST", "PATCH").WithHeaders("Authorization", "Content-Type"));
            });
        builder.Services.AddScoped<IClubRepository>(services =>
        {
            var connectionString = services.GetRequiredService<IConfiguration>().GetConnectionString("ClubsDb");
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new ClubStorageUnavailableException("Clubs persistence is not configured.");
            NpgsqlConnectionStringBuilder settings;
            try { settings = new NpgsqlConnectionStringBuilder(connectionString); }
            catch (ArgumentException)
            {
                throw new ClubStorageUnavailableException("Clubs persistence configuration is invalid.");
            }
            var environment = services.GetRequiredService<IHostEnvironment>();
            if (!environment.IsDevelopment() && !environment.IsEnvironment("Testing") && settings.SslMode != SslMode.VerifyFull)
                throw new ClubStorageUnavailableException("Clubs persistence requires validated TLS.");
            return new EfClubRepository(services.GetRequiredService<ClubsDbContext>());
        });
        builder.Services.AddScoped<Func<IClubRepository>>(services => () => services.GetRequiredService<IClubRepository>());
        builder.Services.AddScoped<ClubService>();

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
        builder.Services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "Clubs API",
                Version = "v1",
                Description = "Club Registry: create and retrieve persisted clubs, with protected role policies."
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
                options.SwaggerEndpoint("/swagger/v1/swagger.json", "Clubs API v1"));
        }


        // All service operations explicitly declare their public/protected classification.
        // Both policies require a nonblank validated sub before either handler executes.
        app.MapGet("/access", (System.Security.Claims.ClaimsPrincipal actor) =>
                TypedResults.Ok(new AccessResponse("Clubs", actor.FindFirst("sub")!.Value, "ClubsRead")))
            .RequireAuthorization("ClubsRead")
            .WithName("CheckClubsReadAccess")
            .WithSummary("Checks read permission without querying or changing business data.");

        app.MapPost("/access", (System.Security.Claims.ClaimsPrincipal actor) =>
                TypedResults.Ok(new AccessResponse("Clubs", actor.FindFirst("sub")!.Value, "ClubsAdmin")))
            .RequireAuthorization("ClubsAdmin")
            .WithName("CheckClubsWriteAccess")
            .WithSummary("Checks club administration permission without changing business data.");

        app.MapClubEndpoints();
        app.Run();
    }
}
