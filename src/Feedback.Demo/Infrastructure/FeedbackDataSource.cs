using Npgsql;

namespace Feedback.Api.Infrastructure;

public static class FeedbackDataSource
{
    public static NpgsqlDataSource Create(string connectionString)
    {
        var settings = new NpgsqlConnectionStringBuilder(connectionString);
        if (settings.SslMode != SslMode.VerifyFull)
        {
            throw new ArgumentException("Feedback storage requires SSL Mode=VerifyFull.");
        }

        // Require certificate-validated TLS even on hosts that support GSS encryption.
        settings.GssEncryptionMode = GssEncryptionMode.Disable;
        settings.IncludeErrorDetail = false;
        settings.LogParameters = false;
        settings.PersistSecurityInfo = false;
        return NpgsqlDataSource.Create(settings.ConnectionString);
    }
}
