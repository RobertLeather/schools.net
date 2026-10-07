using Microsoft.EntityFrameworkCore;
using SchoolsNet.Infrastructure.Persistence;

namespace SchoolsNet.Api.Tests.Persistence;

/// <summary>Phase 0 remaining: school and platform schemas are EF-migrated, not EnsureCreated.</summary>
public sealed class EfMigrationsTests
{
    [Fact]
    public void Platform_context_has_ef_migrations()
    {
        using var db = new PlatformDbContext(
            new DbContextOptionsBuilder<PlatformDbContext>()
                .UseNpgsql("Host=localhost;Database=platform;Username=x;Password=x")
                .Options);

        Assert.NotEmpty(db.Database.GetMigrations());
    }

    [Fact]
    public void School_context_has_ef_migrations()
    {
        using var db = new SchoolDbContext(
            new DbContextOptionsBuilder<SchoolDbContext>()
                .UseNpgsql("Host=localhost;Database=school_oak;Username=x;Password=x")
                .Options);

        Assert.NotEmpty(db.Database.GetMigrations());
    }
}
