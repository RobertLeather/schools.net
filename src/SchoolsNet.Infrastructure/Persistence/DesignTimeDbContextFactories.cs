using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace SchoolsNet.Infrastructure.Persistence;

internal sealed class PlatformDbContextFactory : IDesignTimeDbContextFactory<PlatformDbContext>
{
    public PlatformDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<PlatformDbContext>()
            .UseNpgsql(
                "Host=localhost;Port=5432;Database=platform;Username=schoolsnet;Password=schoolsnet_dev_password",
                npgsql => npgsql.MigrationsAssembly(typeof(PlatformDbContext).Assembly.GetName().Name))
            .Options;

        return new PlatformDbContext(options);
    }
}

internal sealed class SchoolDbContextDesignTimeFactory : IDesignTimeDbContextFactory<SchoolDbContext>
{
    public SchoolDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<SchoolDbContext>()
            .UseNpgsql(
                "Host=localhost;Port=5432;Database=school_oak;Username=schoolsnet;Password=schoolsnet_dev_password",
                npgsql => npgsql.MigrationsAssembly(typeof(SchoolDbContext).Assembly.GetName().Name))
            .Options;

        return new SchoolDbContext(options);
    }
}
