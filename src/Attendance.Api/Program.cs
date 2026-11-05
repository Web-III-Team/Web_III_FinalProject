using Attendance.Api.Contracts;
using Attendance.Api.Security;
using Attendance.Data.Context;
using Attendance.Data.Repositories;
using Attendance.Domain.Services;
using Attendance.Api.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddServiceSecurity(builder.Configuration);
builder.Services.AddHttpClient("EventPlanning", c => c.Timeout = TimeSpan.FromSeconds(5));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<CheckInSessionService>();
if (builder.Environment.IsDevelopment() && builder.Configuration.GetValue<bool>("Attendance:UseInMemory"))
    builder.Services.AddSingleton<ICheckInSessionRepository, InMemoryCheckInSessionRepository>();
else builder.Services.AddScoped<ICheckInSessionRepository, EfCheckInSessionRepository>();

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
app.UseCors("Client");
app.UseAuthentication();
app.UseAuthorization();

// Process liveness only: this is not a database readiness or authentication check.
app.MapGet("/health", () => new HealthResponse("Attendance", "ok"))
    .AllowAnonymous()
    .WithName("AttendanceHealth");

app.MapGet("/access", (System.Security.Claims.ClaimsPrincipal user) =>
    new AccessResponse(user.FindFirst("sub")!.Value, ServiceSecurity.GetAllowedOperations(user)))
    .RequireAuthorization(ServiceSecurity.AccessPolicy)
    .WithName("AttendanceAccess");

app.MapPost("/check-in-sessions", async (OpenSessionRequest request, CheckInSessionService service,
    CancellationToken ct) =>
{
    var result = await service.OpenAsync(request.EventId, ct);
    return result.Error is { } error ? Results.Json(error, statusCode: error.Status)
        : Results.Created($"/check-in-sessions/{request.EventId}", result.Value);
}).RequireAuthorization("attendance.manage");

app.MapGet("/check-in-sessions/{eventId:guid}", async (Guid eventId, CheckInSessionService service,
    CancellationToken ct) =>
{
    var result = await service.GetAsync(eventId, ct);
    return result is null ? Results.NotFound(new ApiErrorResponse(404, "Session not found.", "session_not_found"))
        : Results.Ok(result);
}).RequireAuthorization("attendance.read");

app.MapPost("/check-in-sessions/{eventId:guid}/close", async (Guid eventId,
    CheckInSessionService service, CancellationToken ct) =>
{
    var result = await service.CloseAsync(eventId, ct);
    return result is null ? Results.NotFound(new ApiErrorResponse(404, "Session not found.", "session_not_found"))
        : Results.Ok(result);
}).RequireAuthorization("attendance.manage");

app.Run();

public partial class Program;
