using Registration.Api.Contracts;
using Registration.Api.Security;
using Registration.Data.Context;
using Registration.Data.Repositories;
using Registration.Domain.Services;
using Registration.Api.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddServiceSecurity(builder.Configuration);
builder.Services.AddHttpClient("EventPlanning", c => c.Timeout = TimeSpan.FromSeconds(5));
builder.Services.AddScoped<RegistrationSettingsService>();
if (builder.Environment.IsDevelopment() && builder.Configuration.GetValue<bool>("Registration:UseInMemory"))
    builder.Services.AddSingleton<IRegistrationSettingsRepository, InMemoryRegistrationSettingsRepository>();
else builder.Services.AddScoped<IRegistrationSettingsRepository, EfRegistrationSettingsRepository>();

// The context is resolved only for persistence operations. Startup never migrates or connects.
builder.Services.AddDbContext<RegistrationDbContext>(options =>
    RegistrationDatabase.Configure(options, builder.Configuration.GetConnectionString("Registration")));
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
app.MapGet("/health", () => new HealthResponse("Registration", "ok"))
    .AllowAnonymous()
    .WithName("RegistrationHealth");

app.MapGet("/access", (System.Security.Claims.ClaimsPrincipal user) =>
    new AccessResponse(user.FindFirst("sub")!.Value, ServiceSecurity.GetAllowedOperations(user)))
    .RequireAuthorization(ServiceSecurity.AccessPolicy)
    .WithName("RegistrationAccess");

app.MapPost("/registration-events", async (Registration.Api.Contracts.ConfigureRegistrationRequest request,
    RegistrationSettingsService service, CancellationToken ct) =>
{
    var result = await service.ConfigureAsync(request, ct);
    return result.Error is { } error
        ? Results.Json(error, statusCode: error.Status)
        : Results.Created($"/registration-events/{request.EventId}", result.Value);
}).RequireAuthorization("registration.manage");

app.MapGet("/registration-events/{eventId:guid}", async (Guid eventId,
    RegistrationSettingsService service, CancellationToken ct) =>
{
    var result = await service.GetAsync(eventId, ct);
    return result is null ? Results.NotFound(new Registration.Api.Contracts.ApiErrorResponse(
        404, "Registration settings not found.", "registration_settings_not_found")) : Results.Ok(result);
}).RequireAuthorization("registration.read");

app.Run();

public partial class Program;
