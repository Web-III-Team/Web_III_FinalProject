using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Attendance.Data.Context;

public sealed class AttendanceDbContextFactory : IDesignTimeDbContextFactory<AttendanceDbContext>
{
    public AttendanceDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AttendanceDbContext>();
        AttendanceDatabase.Configure(options, Environment.GetEnvironmentVariable("ConnectionStrings__Attendance"));
        return new AttendanceDbContext(options.Options);
    }
}
