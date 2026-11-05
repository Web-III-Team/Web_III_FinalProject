using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Attendance.Data.Context;

namespace Attendance.IntegrationTests;

public sealed class PersistenceConfigurationTests
{
    [Fact]
    public void Model_UsesServiceOwnedSchemaAndMigrationHistory()
    {
        // Model inspection only; no socket or database is opened.
        var options = new DbContextOptionsBuilder<AttendanceDbContext>();
        AttendanceDatabase.Configure(options, "Host=localhost;Database=configuration_test");
        using var context = new AttendanceDbContext(options.Options);
        Assert.Equal("attendance", context.Model.GetDefaultSchema());
        var relational = options.Options.Extensions.OfType<RelationalOptionsExtension>().Single();
        Assert.Equal("attendance", relational.MigrationsHistoryTableSchema);
        Assert.Equal("__EFMigrationsHistory", relational.MigrationsHistoryTableName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void Configuration_MissingConnection_FailsBeforeDatabaseAccess(string? connection)
    {
        var options = new DbContextOptionsBuilder<AttendanceDbContext>();
        Assert.Throws<InvalidOperationException>(() => AttendanceDatabase.Configure(options, connection));
    }
}
