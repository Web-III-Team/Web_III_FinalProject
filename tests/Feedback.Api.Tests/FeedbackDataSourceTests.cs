using Feedback.Api.Infrastructure;
using Npgsql;

namespace Feedback.Api.Tests;

public sealed class FeedbackDataSourceTests
{
    [Theory]
    [InlineData("Disable")]
    [InlineData("Prefer")]
    [InlineData("Require")]
    [InlineData("VerifyCA")]
    public void RejectsConnectionsWithoutFullCertificateValidation(string mode)
    {
        Assert.Throws<ArgumentException>(() => FeedbackDataSource.Create(
            $"Host=localhost;Database=feedback_test;Username=test;SSL Mode={mode}"));
    }

    [Fact]
    public void EnforcesTlsAndDisablesSensitiveDiagnosticsWithoutConnecting()
    {
        using var source = FeedbackDataSource.Create(
            "Host=localhost;Database=feedback_test;Username=test;SSL Mode=VerifyFull;Include Error Detail=true;Log Parameters=true");
        var settings = new NpgsqlConnectionStringBuilder(source.ConnectionString);
        Assert.Equal(SslMode.VerifyFull, settings.SslMode);
        Assert.Equal(GssEncryptionMode.Disable, settings.GssEncryptionMode);
        Assert.False(settings.IncludeErrorDetail);
        Assert.False(settings.LogParameters);
        Assert.False(settings.PersistSecurityInfo);
    }
}
