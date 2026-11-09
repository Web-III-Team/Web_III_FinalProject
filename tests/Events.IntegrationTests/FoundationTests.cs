using System.Net;
using System.Text.Json;
using Events.Data.Context;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Events.IntegrationTests;

public sealed class FoundationTests(FoundationFactory factory) : IClassFixture<FoundationFactory>
{
    // Configuration-only placeholder: no test opens a database connection.
    private const string TestConnection = "Host=localhost;Database=foundation_configuration_only;Username=unused";

    [Fact]
    public async Task Health_NoTokenOrDatabase_ReturnsLivenessContract()
    {
        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Events", body.RootElement.GetProperty("service").GetString());
        Assert.Equal("ok", body.RootElement.GetProperty("status").GetString());
        Assert.Equal(2, body.RootElement.EnumerateObject().Count());
    }

    [Fact]
    public async Task Health_Post_ReturnsMethodNotAllowed()
    {
        using var client = factory.CreateClient();
        using var response = await client.PostAsync("/health", null);
        Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
    }

    [Fact]
    public async Task EventList_NotImplemented_ReturnsMethodNotAllowed()
    {
        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/events");
        Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
    }

    [Fact]
    public void Persistence_Configured_UsesPostgresAndOwnedSchema()
    {
        using var configured = factory.WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, config) =>
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:EventsDb"] = TestConnection
                })));
        using var scope = configured.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<EventsDbContext>();
        Assert.Equal("Npgsql.EntityFrameworkCore.PostgreSQL", context.Database.ProviderName);
        Assert.Equal("events", context.Model.GetDefaultSchema());
        var model = Assert.Single(context.Model.GetEntityTypes());
        Assert.Equal("event", model.GetTableName());
        Assert.Empty(model.GetForeignKeys());
        var options = context.GetService<IDbContextOptions>();
        var relational = Assert.Single(options.Extensions.OfType<RelationalOptionsExtension>());
        Assert.Equal("events", relational.MigrationsHistoryTableSchema);
        Assert.Equal("__EFMigrationsHistory", relational.MigrationsHistoryTableName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Persistence_MissingConnection_RejectsResolutionButHealthStillWorks(string? connection)
    {
        using var configured = factory.WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, config) =>
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:EventsDb"] = connection
                })));
        using var client = configured.CreateClient();
        using var response = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var scope = configured.Services.CreateScope();
        var error = Assert.Throws<InvalidOperationException>(() =>
            scope.ServiceProvider.GetRequiredService<EventsDbContext>());
        Assert.Contains("ConnectionStrings:EventsDb", error.Message);
    }

    [Fact]
    public async Task Swagger_OutsideDevelopment_ReturnsNotFound()
    {
        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/swagger/v1/swagger.json");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}

