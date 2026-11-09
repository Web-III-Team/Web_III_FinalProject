using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Registration.Data.Context;

public sealed class RegistrationDbContextFactory : IDesignTimeDbContextFactory<RegistrationDbContext>
{
    public RegistrationDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<RegistrationDbContext>();
        RegistrationDatabase.Configure(options, Environment.GetEnvironmentVariable("ConnectionStrings__Registration"));
        return new RegistrationDbContext(options.Options);
    }
}
