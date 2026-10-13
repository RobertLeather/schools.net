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
        Assert.Contains(db.Database.GetMigrations(), name => name.Contains("AddCountries"));
        var tables = db.Model.GetEntityTypes().Select(t => t.GetTableName()).ToHashSet();
        Assert.Contains("countries", tables);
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

    [Fact]
    public void School_migrations_include_phase6_engagement_tables()
    {
        using var db = new SchoolDbContext(
            new DbContextOptionsBuilder<SchoolDbContext>()
                .UseNpgsql("Host=localhost;Database=school_oak;Username=x;Password=x")
                .Options);

        Assert.Contains(db.Database.GetMigrations(), name => name.Contains("Phase6Engagement"));
        var tables = db.Model.GetEntityTypes().Select(t => t.GetTableName()).ToHashSet();
        Assert.Contains("communication_messages", tables);
        Assert.Contains("communication_recipients", tables);
        Assert.Contains("custom_recipient_lists", tables);
        Assert.Contains("school_events", tables);
        Assert.Contains("event_assignments", tables);
        Assert.Contains("improvement_priorities", tables);
        Assert.Contains("lesson_observations", tables);
    }
}
