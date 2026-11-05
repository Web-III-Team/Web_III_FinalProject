using Registration.Api.Contracts;
using Registration.Api.Security;
using Registration.Data.Context;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddServiceSecurity(builder.Configuration);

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

app.Run();

public partial class Program;
