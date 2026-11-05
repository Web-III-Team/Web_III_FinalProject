using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Registration.Data.Context;

namespace Registration.IntegrationTests;

public sealed class PersistenceConfigurationTests
{
    [Fact]
    public void Model_UsesServiceOwnedSchemaAndMigrationHistory()
    {
        // Model inspection only; no socket or database is opened.
        var options = new DbContextOptionsBuilder<RegistrationDbContext>();
        RegistrationDatabase.Configure(options, "Host=localhost;Database=configuration_test");
        using var context = new RegistrationDbContext(options.Options);
        Assert.Equal("registration", context.Model.GetDefaultSchema());
        var relational = options.Options.Extensions.OfType<RelationalOptionsExtension>().Single();
        Assert.Equal("registration", relational.MigrationsHistoryTableSchema);
        Assert.Equal("__EFMigrationsHistory", relational.MigrationsHistoryTableName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void Configuration_MissingConnection_FailsBeforeDatabaseAccess(string? connection)
    {
        var options = new DbContextOptionsBuilder<RegistrationDbContext>();
        Assert.Throws<InvalidOperationException>(() => RegistrationDatabase.Configure(options, connection));
    }
}
