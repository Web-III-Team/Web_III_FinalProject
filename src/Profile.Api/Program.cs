using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using Profile.Api.Application;
using Profile.Api.Contracts;
using Profile.Api.Endpoints;
using Profile.Api.Security;
using Profile.Data.Context;
using Profile.Data.Repositories;
using Profile.Data.Storage;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();

// ── Authentication & authorization ───────────────────────────────────────────
builder.Services.AddProfileSecurity(builder.Configuration);

// ── Persistence ──────────────────────────────────────────────────────────────
// In-memory mode is for Development and tests only. It is never a fallback for database or storage failures.
var useInMemory = (builder.Environment.IsDevelopment() || builder.Environment.IsEnvironment("Testing"))
    && builder.Configuration.GetValue<bool>("Profile:UseInMemory");
if (useInMemory)
{
    builder.Services.AddSingleton<IProfileRepository, InMemoryProfileRepository>();
    builder.Services.AddSingleton<InMemoryProfileImageStore>();
    builder.Services.AddSingleton<IProfileImageStore>(sp => sp.GetRequiredService<InMemoryProfileImageStore>());
}
else
{
    builder.Services.AddDbContext<ProfileDbContext>(options =>
    {
        var connectionString = builder.Configuration.GetConnectionString("ProfileDb");
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new ProfileRepositoryUnavailableException("Profile storage is not configured.");
        options.UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory", "profile"));
    });
    builder.Services.AddScoped<IProfileRepository, EfProfileRepository>();

    var storage = builder.Configuration.GetSection("Supabase").Get<SupabaseStorageOptions>() ?? new SupabaseStorageOptions();
    builder.Services.AddSingleton(storage);
    builder.Services.AddHttpClient<IProfileImageStore, SupabaseProfileImageStore>(client => client.Timeout = TimeSpan.FromSeconds(10));
}

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<ProfileService>();

// ── Upload rate limit (M5-08): per signed-in user, see ProfileImageRules ────
builder.Services.AddProfileUploadRateLimiting();

// ── CORS (browser clients only; listed origins from configuration) ───────────
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
    policy.WithOrigins(allowedOrigins).WithMethods("GET", "PUT").WithHeaders("Authorization", "Content-Type")));

// ── Swagger ──────────────────────────────────────────────────────────────────
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Profile API",
        Version = "v1",
        Description = "Profile pictures that follow the account across devices. Every profile route requires a bearer token whose sub matches the route's userId.",
    });
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Supabase access token.",
    });
    options.OperationFilter<BearerOperationFilter>();
});

var app = builder.Build();
app.MapDefaultEndpoints();

// Unhandled dependency failures (e.g. missing configuration found while resolving services) become a generic
// 503; anything else a generic 500. Neither response includes exception details.
app.UseExceptionHandler(errorApp => errorApp.Run(async context =>
{
    var error = context.Features.Get<IExceptionHandlerFeature>()?.Error;
    var body = error is ProfileRepositoryUnavailableException or ProfileStorageUnavailableException
        ? new ApiErrorResponse(503, "Profile storage is temporarily unavailable.", "storage_unavailable")
        : new ApiErrorResponse(500, "Something went wrong.", "internal_error");
    context.Response.StatusCode = body.Status;
    await context.Response.WriteAsJsonAsync(body);
}));

// Swagger is Development-only documentation; it runs before authorization so the fallback policy
// (which protects every endpoint without explicit metadata) doesn't block the docs page.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/swagger/v1/swagger.json", "Profile API v1"));
}

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
// After authorization: anonymous callers get 401 and other users get 403 before any upload allowance is used.
app.UseRateLimiter();

app.MapProfileEndpoints();

app.Run();

/// <summary>Entry point; public for WebApplicationFactory.</summary>
public partial class Program;
