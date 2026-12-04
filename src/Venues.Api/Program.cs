using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Venues.Api.Contracts;
using Venues.Api.Services;
using Venues.Data.Context;
using Venues.Data.Repositories;
using Venues.Domain.Services;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();

// ── Authentication & Authorization ────────────────────────────────────────────
var authority = builder.Configuration["Auth:Authority"]?.Trim().TrimEnd('/') ?? string.Empty;
var audience  = builder.Configuration["Auth:Audience"]?.Trim()               ?? "authenticated";
var configured = Uri.TryCreate(authority, UriKind.Absolute, out var authorityUri)
    && authorityUri.Scheme == Uri.UriSchemeHttps
    && !string.IsNullOrWhiteSpace(audience);

builder.Services.AddAuthentication("Bearer")
    .AddJwtBearer("Bearer", options =>
    {
        options.MapInboundClaims      = false;
        options.IncludeErrorDetails   = false;
        options.RequireHttpsMetadata  = true;
        options.TokenValidationParameters = new()
        {
            ValidateIssuer           = true,
            ValidateAudience         = true,
            ValidateLifetime         = true,
            ValidateIssuerSigningKey = true,
            RequireSignedTokens      = true,
            RequireExpirationTime    = true,
            ClockSkew                = TimeSpan.FromSeconds(30),
            NameClaimType            = "sub",
            RoleClaimType            = "user_role",
        };
        if (configured)
        {
            options.Authority = authority;
            options.Audience  = audience;
        }
        else
        {
            // Fail every protected request explicitly when provider is unconfigured.
            options.Events = new Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerEvents
            {
                OnMessageReceived = ctx =>
                {
                    ctx.Fail("Authentication provider is not configured.");
                    return Task.CompletedTask;
                }
            };
        }
    });

builder.Services.AddAuthorizationBuilder()
    // New endpoints are protected unless they explicitly opt out with AllowAnonymous (finding F5).
    .SetFallbackPolicy(new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .RequireClaim("user_role", "student", "organizer", "staff")
        .Build())
    .AddPolicy("OrganizerWrite", policy =>
        policy.RequireAuthenticatedUser()
              .RequireClaim("user_role", "organizer", "staff"))
    // Reads need a member role, like every other service's read policy (finding F4).
    .AddPolicy("AuthenticatedRead", policy =>
        policy.RequireAuthenticatedUser()
              .RequireClaim("user_role", "student", "organizer", "staff"));

// ── Persistence ───────────────────────────────────────────────────────────────
var useInMemory = builder.Configuration.GetValue<bool>("Venues:UseInMemory");
if (useInMemory)
{
    builder.Services.AddSingleton<IVenueRepository, InMemoryVenueRepository>();
    builder.Services.AddDbContext<VenuesDbContext>(opt =>
        opt.UseInMemoryDatabase("VenuesDev"));
}
else
{
    var connStr = builder.Configuration.GetConnectionString("VenuesDb")
        ?? throw new InvalidOperationException("ConnectionStrings:VenuesDb is required in production mode.");
    builder.Services.AddDbContext<VenuesDbContext>(opt =>
        opt.UseNpgsql(connStr, npg => npg.MigrationsHistoryTable("__efmigrations", "venues")));
    builder.Services.AddScoped<IVenueRepository, EfVenueRepository>();
}

// ── Application Services ──────────────────────────────────────────────────────
builder.Services.AddScoped<VenueBookingService>();

// ── Swagger ───────────────────────────────────────────────────────────────────
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "Venue Booking API",
        Version = "v1"
    });
    options.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Enter your Supabase access token."
    });
    options.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

// ── CORS (browser client origins from configuration, finding F8) ─────────────
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
    policy.WithOrigins(allowedOrigins).WithMethods("GET", "POST").WithHeaders("Authorization", "Content-Type")));

var app = builder.Build();
app.MapDefaultEndpoints();

// Swagger is Development-only docs; it runs before authorization so the fallback policy doesn't block it.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(o => o.SwaggerEndpoint("/swagger/v1/swagger.json", "Venue Booking v1"));
}

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

// ── Endpoints ─────────────────────────────────────────────────────────────────

// GET /rooms — authenticated read (organizers and students)
app.MapGet("/rooms",
    [Authorize(Policy = "AuthenticatedRead")]
    async Task<Ok<IReadOnlyList<RoomResponse>>>
    (VenueBookingService svc, CancellationToken ct)
        => TypedResults.Ok(await svc.ListRoomsAsync(ct)))
    .WithName("ListRooms")
    .WithSummary("List all available rooms")
    .WithTags("Rooms");

// POST /venue-bookings — organizers only
app.MapPost("/venue-bookings",
    [Authorize(Policy = "OrganizerWrite")]
    async Task<Results<Created<BookingResponse>, BadRequest<ApiErrorResponse>, NotFound<ApiErrorResponse>, Conflict<ApiErrorResponse>>>
    (CreateBookingRequest req, VenueBookingService svc, CancellationToken ct) =>
    {
        if (req.RoomId == Guid.Empty || req.EventId == Guid.Empty)
            return TypedResults.BadRequest(new ApiErrorResponse(400, "Invalid request", "invalid_ids"));

        var (booking, code, title) = await svc.CreateBookingAsync(req, ct);

        if (booking is null)
        {
            return code switch
            {
                "room_not_found" => TypedResults.NotFound(new ApiErrorResponse(404, title!, code!)),
                _                => TypedResults.Conflict(new ApiErrorResponse(409, title!, code!))
            };
        }

        return TypedResults.Created($"/venue-bookings/{booking.Id}", booking);
    })
    .WithName("CreateBooking")
    .WithSummary("Book a room for an event (organizers only)")
    .WithTags("Bookings");

// GET /venue-bookings/{id}
app.MapGet("/venue-bookings/{id:guid}",
    [Authorize(Policy = "AuthenticatedRead")]
    async Task<Results<Ok<BookingResponse>, NotFound<ApiErrorResponse>>>
    (Guid id, VenueBookingService svc, CancellationToken ct) =>
    {
        var booking = await svc.GetBookingAsync(id, ct);
        return booking is null
            ? TypedResults.NotFound(new ApiErrorResponse(404, "Booking not found", "booking_not_found"))
            : TypedResults.Ok(booking);
    })
    .WithName("GetBooking")
    .WithSummary("Get a venue booking by ID")
    .WithTags("Bookings");

// POST /venue-bookings/{id}/cancel — organizers only
app.MapPost("/venue-bookings/{id:guid}/cancel",
    [Authorize(Policy = "OrganizerWrite")]
    async Task<Results<Ok, NotFound<ApiErrorResponse>, Conflict<ApiErrorResponse>>>
    (Guid id, VenueBookingService svc, CancellationToken ct) =>
    {
        var (found, code, title) = await svc.CancelBookingAsync(id, ct);
        if (!found)
        {
            return code == "booking_not_found"
                ? TypedResults.NotFound(new ApiErrorResponse(404, title!, code!))
                : TypedResults.Conflict(new ApiErrorResponse(409, title!, code!));
        }
        return TypedResults.Ok();
    })
    .WithName("CancelBooking")
    .WithSummary("Cancel a venue booking (organizers only)")
    .WithTags("Bookings");

app.Run();

public partial class Program { }
