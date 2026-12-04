using Feedback.Api.Application;
using Feedback.Api.Contracts;
using Feedback.Data.Repositories;
using Feedback.Domain.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Feedback.Data.Context;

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
    .SetFallbackPolicy(new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .RequireClaim("user_role", "student", "organizer", "staff")
        .Build())
    .AddPolicy("StudentSubmit", policy =>
        policy.RequireAuthenticatedUser()
              .RequireClaim("user_role", "student", "organizer", "staff"))
    .AddPolicy("AuthenticatedRead", policy =>
        policy.RequireAuthenticatedUser()
              .RequireClaim("user_role", "student", "organizer", "staff"));

// ── Persistence ───────────────────────────────────────────────────────────────
var useInMemory = builder.Configuration.GetValue<bool>("Feedback:UseInMemory");
if (useInMemory)
{
    builder.Services.AddSingleton<IFeedbackRepository, InMemoryFeedbackRepository>();
    builder.Services.AddDbContext<FeedbackDbContext>(opt =>
        opt.UseInMemoryDatabase("FeedbackDev"));
}
else
{
    var connStr = builder.Configuration.GetConnectionString("FeedbackDb")
        ?? throw new InvalidOperationException("ConnectionStrings:FeedbackDb is required.");
    builder.Services.AddDbContext<FeedbackDbContext>(opt =>
        opt.UseNpgsql(connStr, npg => npg.MigrationsHistoryTable("__efmigrations", "feedback")));
    builder.Services.AddScoped<IFeedbackRepository, EfFeedbackRepository>();
}

// ── Attendance verification (Feedback → Attendance, contract §3 C5) ──────────
// Fails closed. Skipping verification is an explicit Development-only opt-in, never a silent default.
if (builder.Environment.IsDevelopment() && builder.Configuration.GetValue<bool>("Feedback:AllowUnverifiedAttendance"))
    builder.Services.AddSingleton<Feedback.Api.Integration.IAttendanceVerifier, Feedback.Api.Integration.UnverifiedDevelopmentAttendanceVerifier>();
else
    builder.Services.AddHttpClient<Feedback.Api.Integration.IAttendanceVerifier, Feedback.Api.Integration.HttpAttendanceVerifier>(
        client => client.Timeout = TimeSpan.FromSeconds(5));

// ── Application Services ──────────────────────────────────────────────────────
builder.Services.AddScoped<FeedbackService>();

// ── Swagger ───────────────────────────────────────────────────────────────────
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "Event Feedback API",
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
    app.UseSwaggerUI(o => o.SwaggerEndpoint("/swagger/v1/swagger.json", "Event Feedback v1"));
}

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

// ── Endpoints ─────────────────────────────────────────────────────────────────

// POST /feedback — authenticated students, organizers, staff
app.MapPost("/feedback",
    [Authorize(Policy = "StudentSubmit")]
    async Task<Results<Created<FeedbackResponse>, BadRequest<ApiErrorResponse>, Conflict<ApiErrorResponse>, JsonHttpResult<ApiErrorResponse>>>
    (SubmitFeedbackRequest req, System.Security.Claims.ClaimsPrincipal user, HttpRequest http, FeedbackService svc, CancellationToken ct) =>
    {
        // Identity and token come only from the validated request, never from the body.
        var subjects = user.FindAll("sub").ToArray();
        var studentId = subjects.Length == 1 && Guid.TryParse(subjects[0].Value, out var sub) ? sub : Guid.Empty;
        var header = http.Headers.Authorization.ToString();
        var token = header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) ? header["Bearer ".Length..].Trim() : "";

        var (result, code, title) = await svc.SubmitAsync(req, studentId, token, ct);
        if (result is null)
        {
            return code switch
            {
                "dependency_unavailable" => TypedResults.Json(new ApiErrorResponse(503, title!, code!), statusCode: 503),
                "attendance_forbidden"   => TypedResults.Json(new ApiErrorResponse(403, title!, code!), statusCode: 403),
                "duplicate_feedback"     => TypedResults.Conflict(new ApiErrorResponse(409, title!, code!)),
                _                        => TypedResults.BadRequest(new ApiErrorResponse(400, title!, code!))
            };
        }
        return TypedResults.Created($"/feedback/{result.Id}", result);
    })
    .WithName("SubmitFeedback")
    .WithSummary("Submit feedback for an event attendance")
    .WithTags("Feedback");

// GET /feedback/{id}
app.MapGet("/feedback/{id:guid}",
    [Authorize(Policy = "AuthenticatedRead")]
    async Task<Results<Ok<FeedbackResponse>, NotFound<ApiErrorResponse>>>
    (Guid id, FeedbackService svc, CancellationToken ct) =>
    {
        var feedback = await svc.GetAsync(id, ct);
        return feedback is null
            ? TypedResults.NotFound(new ApiErrorResponse(404, "Feedback not found", "feedback_not_found"))
            : TypedResults.Ok(feedback);
    })
    .WithName("GetFeedback")
    .WithSummary("Get a feedback submission by ID")
    .WithTags("Feedback");

// GET /events/{eventId}/feedback-summary — public endpoint
app.MapGet("/events/{eventId}/feedback-summary",
    async Task<Results<Ok<FeedbackSummaryResponse>, BadRequest<ApiErrorResponse>>>
    (string eventId, FeedbackService svc, CancellationToken ct) =>
    {
        if (!Guid.TryParse(eventId, out var id) || id == Guid.Empty)
            return TypedResults.BadRequest(new ApiErrorResponse(400, "Invalid event ID", "invalid_event_id"));

        return TypedResults.Ok(await svc.GetSummaryAsync(id, ct));
    })
    .AllowAnonymous()   // intentionally public (contract §2.2)
    .WithName("GetFeedbackSummary")
    .WithSummary("Get feedback summary for an event (public)")
    .WithTags("Summary");

app.Run();

public partial class Program { }
