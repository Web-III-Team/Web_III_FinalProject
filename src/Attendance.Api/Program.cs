using Attendance.Api.Contracts;
using Attendance.Api.Security;
using Attendance.Data.Context;
using Attendance.Data.Repositories;
using Attendance.Domain.Services;
using Attendance.Api.Services;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddServiceSecurity(builder.Configuration);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options => options.SwaggerDoc("v1", new OpenApiInfo
{
    Title = "Club Events Attendance API", Version = "v1",
    Description = "Check-in sessions and attendance. Protected operations require a validated bearer token with a trusted user_role claim."
}));
builder.Services.AddHttpClient("EventPlanning", c => c.Timeout = TimeSpan.FromSeconds(5))
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddHttpClient("Registration", c => c.Timeout = TimeSpan.FromSeconds(5));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<CheckInSessionService>();
builder.Services.AddScoped<AttendanceService>();
if (builder.Environment.IsDevelopment() && builder.Configuration.GetValue<bool>("Attendance:UseInMemory"))
{
    builder.Services.AddSingleton<ICheckInSessionRepository, InMemoryCheckInSessionRepository>();
    builder.Services.AddSingleton<IAttendanceRecordRepository, InMemoryAttendanceRecordRepository>();
}
else
{
    builder.Services.AddScoped<ICheckInSessionRepository, EfCheckInSessionRepository>();
    builder.Services.AddScoped<IAttendanceRecordRepository, EfAttendanceRecordRepository>();
}

// The context is resolved only for persistence operations. Startup never migrates or connects.
builder.Services.AddDbContext<AttendanceDbContext>(options =>
    AttendanceDatabase.Configure(options, builder.Configuration.GetConnectionString("Attendance")));
builder.Services.AddCors(options => options.AddPolicy("Client", policy =>
{
    var origins = builder.Configuration.GetSection("Client:AllowedOrigins").Get<string[]>() ?? [];
    if (origins.Length > 0)
    {
        policy.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod();
    }
}));

var app = builder.Build();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
app.UseCors("Client");
app.UseAuthentication();
app.UseAuthorization();

// Process liveness only: this is not a database readiness or authentication check.
app.MapGet("/health", () => new HealthResponse("Attendance", "ok"))
    .AllowAnonymous()
    .WithName("AttendanceHealth").WithSummary("Check Attendance process liveness");

app.MapGet("/access", (System.Security.Claims.ClaimsPrincipal user) =>
    new AccessResponse(user.FindFirst("sub")!.Value, ServiceSecurity.GetAllowedOperations(user)))
    .RequireAuthorization(ServiceSecurity.AccessPolicy)
    .WithName("AttendanceAccess").WithSummary("List validated caller permissions");

app.MapPost("/check-in-sessions", async (OpenSessionRequest request, CheckInSessionService service, HttpRequest http,
    CancellationToken ct) =>
{
    var token = http.Headers.Authorization.ToString();
    if (!token.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)) return Results.Unauthorized();
    var result = await service.OpenAsync(request.EventId, token[7..].Trim(), ct);
    return result.Error is { } error ? Results.Json(error, statusCode: error.Status)
        : Results.Created($"/check-in-sessions/{request.EventId}", result.Value);
}).RequireAuthorization("attendance.manage")
    .WithName("OpenCheckInSession").WithSummary("Open check-in for a published event")
    .WithDescription("Requires attendance.manage. Event Planning must confirm a published event; dependency outages return 503 without writing.")
    .Produces<SessionResponse>(201).Produces<ApiErrorResponse>(404)
    .Produces<ApiErrorResponse>(409).Produces<ApiErrorResponse>(503).Produces<ApiErrorResponse>(403);

app.MapGet("/check-in-sessions/{eventId:guid}", async (Guid eventId, CheckInSessionService service,
    CancellationToken ct) =>
{
    var result = await service.GetAsync(eventId, ct);
    return result is null ? Results.NotFound(new ApiErrorResponse(404, "Session not found.", "session_not_found"))
        : Results.Ok(result);
}).RequireAuthorization("attendance.read")
    .WithName("GetCheckInSession").WithSummary("Read a check-in session")
    .Produces<SessionResponse>().Produces<ApiErrorResponse>(404);

app.MapPost("/check-in-sessions/{eventId:guid}/close", async (Guid eventId,
    CheckInSessionService service, CancellationToken ct) =>
{
    var result = await service.CloseAsync(eventId, ct);
    return result is null ? Results.NotFound(new ApiErrorResponse(404, "Session not found.", "session_not_found"))
        : Results.Ok(result);
}).RequireAuthorization("attendance.manage")
    .WithName("CloseCheckInSession").WithSummary("Close a check-in session")
    .WithDescription("Repeated closure returns the original closure time.")
    .Produces<SessionResponse>().Produces<ApiErrorResponse>(404);

app.MapPost("/check-in-sessions/{eventId:guid}/check-ins", async (Guid eventId, CheckInRequest request,
    HttpRequest http, AttendanceService service, CancellationToken ct) =>
{
    var token = http.Headers.Authorization.ToString();
    if (!token.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)) return Results.Unauthorized();
    var result = await service.CheckInAsync(eventId, request.RegistrationId, token[7..].Trim(), ct);
    return result.Error is { } error ? Results.Json(error, statusCode: error.Status)
        : Results.Created($"/attendance/{result.Value!.Id}", result.Value);
}).RequireAuthorization("attendance.write")
    .WithName("CheckInAttendee").WithSummary("Check in an actively registered attendee")
    .WithDescription("Requires attendance.write. Registration eligibility is verified over HTTP before writing; dependency outages return 503.")
    .Produces<AttendanceResponse>(201).Produces<ApiErrorResponse>(404)
    .Produces<ApiErrorResponse>(409).Produces<ApiErrorResponse>(503);

app.MapGet("/attendance/{id:guid}", async (Guid id, System.Security.Claims.ClaimsPrincipal user,
    AttendanceService service, CancellationToken ct) =>
{
    var result = await service.GetAsync(id, ct);
    if (result is null) return Results.NotFound(new ApiErrorResponse(404, "Attendance not found.", "attendance_not_found"));
    var own = result.StudentId.ToString() == user.FindFirst("sub")!.Value;
    var staff = user.HasClaim("user_role", "staff") || user.HasClaim("user_role", "organizer");
    return own || staff ? Results.Ok(result) : Results.Forbid();
}).RequireAuthorization("attendance.read")
    .WithName("GetAttendance").WithSummary("Read an owned or staff-accessible attendance record")
    .Produces<AttendanceResponse>().Produces<ApiErrorResponse>(404).Produces(403);

app.Run();

public partial class Program;
