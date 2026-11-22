using Registration.Api.Contracts;
using Registration.Api.Security;
using Registration.Data.Context;
using Registration.Data.Repositories;
using Registration.Domain.Services;
using Registration.Api.Services;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddServiceSecurity(builder.Configuration);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options => options.SwaggerDoc("v1", new OpenApiInfo
{
    Title = "Club Events Registration API", Version = "v1",
    Description = "Registration setup, signup and cancellation. Protected operations require a validated bearer token with a trusted user_role claim."
}));
builder.Services.AddHttpClient("EventPlanning", c => c.Timeout = TimeSpan.FromSeconds(5))
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddScoped<RegistrationSettingsService>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<EventRegistrationService>();
if (builder.Environment.IsDevelopment() && builder.Configuration.GetValue<bool>("Registration:UseInMemory"))
{
    builder.Services.AddSingleton<IRegistrationSettingsRepository, InMemoryRegistrationSettingsRepository>();
    builder.Services.AddSingleton<IEventRegistrationRepository, InMemoryEventRegistrationRepository>();
}
else builder.Services.AddScoped<IRegistrationSettingsRepository, EfRegistrationSettingsRepository>();
if (!(builder.Environment.IsDevelopment() && builder.Configuration.GetValue<bool>("Registration:UseInMemory")))
    builder.Services.AddScoped<IEventRegistrationRepository, EfEventRegistrationRepository>();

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
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
app.UseCors("Client");
app.UseAuthentication();
app.UseAuthorization();

// Process liveness only: this is not a database readiness or authentication check.
app.MapGet("/health", () => new HealthResponse("Registration", "ok"))
    .AllowAnonymous()
    .WithName("RegistrationHealth").WithSummary("Check Registration process liveness");

app.MapGet("/access", (System.Security.Claims.ClaimsPrincipal user) =>
    new AccessResponse(user.FindFirst("sub")!.Value, ServiceSecurity.GetAllowedOperations(user)))
    .RequireAuthorization(ServiceSecurity.AccessPolicy)
    .WithName("RegistrationAccess").WithSummary("List validated caller permissions");

app.MapPost("/registration-events", async (Registration.Api.Contracts.ConfigureRegistrationRequest request,
    RegistrationSettingsService service, HttpRequest http, CancellationToken ct) =>
{
    var token = http.Headers.Authorization.ToString();
    if (!token.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)) return Results.Unauthorized();
    var result = await service.ConfigureAsync(request, token[7..].Trim(), ct);
    return result.Error is { } error
        ? Results.Json(error, statusCode: error.Status)
        : Results.Created($"/registration-events/{request.EventId}", result.Value);
}).RequireAuthorization("registration.manage")
    .WithName("ConfigureRegistration").WithSummary("Configure signups for a published event")
    .WithDescription("Requires registration.manage. Event Planning must confirm a published event; dependency outages return 503 without writing.")
    .Produces<RegistrationSettingsResponse>(201).Produces<ApiErrorResponse>(400)
    .Produces<ApiErrorResponse>(409).Produces<ApiErrorResponse>(503).Produces<ApiErrorResponse>(403);

app.MapGet("/registration-events/{eventId:guid}", async (Guid eventId,
    RegistrationSettingsService service, HttpRequest http, CancellationToken ct) =>
{
    var result = await service.GetAsync(eventId, ct);
    return result is null ? Results.NotFound(new Registration.Api.Contracts.ApiErrorResponse(
        404, "Registration settings not found.", "registration_settings_not_found")) : Results.Ok(result);
}).RequireAuthorization("registration.read")
    .WithName("GetRegistrationSettings").WithSummary("Read event signup settings and remaining capacity")
    .Produces<RegistrationSettingsResponse>().Produces<ApiErrorResponse>(404);

app.MapPost("/registrations", async (Registration.Api.Contracts.RegisterForEventRequest request,
    System.Security.Claims.ClaimsPrincipal user, EventRegistrationService service, CancellationToken ct) =>
{
    var result = await service.RegisterAsync(request.EventId, Guid.Parse(user.FindFirst("sub")!.Value), ct);
    return result.Error is { } error ? Results.Json(error, statusCode: error.Status)
        : Results.Created($"/registrations/{result.Value!.Id}", result.Value);
}).RequireAuthorization("registration.write")
    .WithName("RegisterForEvent").WithSummary("Register the authenticated student for an event")
    .WithDescription("The student ID comes from the validated bearer token. Requires registration.write.")
    .Produces<EventRegistrationResponse>(201).Produces<ApiErrorResponse>(404).Produces<ApiErrorResponse>(409);

app.MapGet("/registrations/{id:guid}", async (Guid id, System.Security.Claims.ClaimsPrincipal user,
    EventRegistrationService service, CancellationToken ct) =>
{
    var result = await service.GetAsync(id, ct);
    if (result is null) return Results.NotFound(new Registration.Api.Contracts.ApiErrorResponse(
        404, "Registration not found.", "registration_not_found"));
    var own = result.StudentId.ToString() == user.FindFirst("sub")!.Value;
    var staff = user.HasClaim("user_role", "staff") || user.HasClaim("user_role", "organizer");
    return own || staff ? Results.Ok(result) : Results.Forbid();
}).RequireAuthorization("registration.read")
    .WithName("GetRegistration").WithSummary("Read an owned or staff-accessible registration")
    .Produces<EventRegistrationResponse>().Produces<ApiErrorResponse>(404).Produces(403);

app.MapPost("/registrations/{id:guid}/cancel", async (Guid id,
    System.Security.Claims.ClaimsPrincipal user, EventRegistrationService service, CancellationToken ct) =>
{
    var result = await service.CancelAsync(id, Guid.Parse(user.FindFirst("sub")!.Value), ct);
    return result.Error is { } error ? Results.Json(error, statusCode: error.Status) : Results.Ok(result.Value);
}).RequireAuthorization("registration.write")
    .WithName("CancelRegistration").WithSummary("Cancel an owned registration")
    .WithDescription("Cancellation is idempotent and releases capacity once.")
    .Produces<EventRegistrationResponse>().Produces<ApiErrorResponse>(404);

app.Run();

public partial class Program;
