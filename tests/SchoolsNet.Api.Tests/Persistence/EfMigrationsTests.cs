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
        Assert.Contains(db.Database.GetMigrations(), name => name.Contains("AddLanguages"));
        Assert.Contains(db.Database.GetMigrations(), name => name.Contains("TenantCountryAndLanguageCulture"));
        Assert.Contains(db.Database.GetMigrations(), name => name.Contains("AddSchoolYears"));
        var tables = db.Model.GetEntityTypes().Select(t => t.GetTableName()).ToHashSet();
        Assert.Contains("countries", tables);
        Assert.Contains("language", tables);
        Assert.Contains("year", tables);

        var language = db.Model.FindEntityType(typeof(SchoolsNet.Domain.Tenancy.Language));
        Assert.NotNull(language);
        Assert.Equal(typeof(Guid), language.FindProperty(nameof(SchoolsNet.Domain.Tenancy.Language.Id))!.ClrType);
        Assert.Equal(typeof(Guid), language.FindProperty(nameof(SchoolsNet.Domain.Tenancy.Language.CountryId))!.ClrType);
        Assert.Equal(nameof(SchoolsNet.Domain.Tenancy.Language.Id), language.FindPrimaryKey()!.Properties.Single().Name);
        Assert.Equal(typeof(string), language.FindProperty(nameof(SchoolsNet.Domain.Tenancy.Language.CultureCode))!.ClrType);
        Assert.Contains(language.GetForeignKeys(), foreignKey =>
            foreignKey.PrincipalEntityType.ClrType == typeof(SchoolsNet.Domain.Tenancy.Country)
            && foreignKey.DeleteBehavior == DeleteBehavior.Restrict);

        var tenant = db.Model.FindEntityType(typeof(SchoolsNet.Domain.Tenancy.Tenant));
        Assert.NotNull(tenant);
        Assert.Equal(typeof(Guid?), tenant.FindProperty(nameof(SchoolsNet.Domain.Tenancy.Tenant.CountryId))!.ClrType);
        Assert.Contains(tenant.GetForeignKeys(), foreignKey =>
            foreignKey.PrincipalEntityType.ClrType == typeof(SchoolsNet.Domain.Tenancy.Country)
            && foreignKey.DeleteBehavior == DeleteBehavior.Restrict);

        var year = db.Model.FindEntityType(typeof(SchoolsNet.Domain.Tenancy.SchoolYear));
        Assert.NotNull(year);
        Assert.Equal("year", year.GetTableName());
        Assert.Equal("public", year.GetSchema());
        Assert.Equal("YearId", year.FindProperty(nameof(SchoolsNet.Domain.Tenancy.SchoolYear.Id))!
            .GetColumnName(Microsoft.EntityFrameworkCore.Metadata.StoreObjectIdentifier.Table("year", "public")));
        Assert.Equal("sequence", year.FindProperty(nameof(SchoolsNet.Domain.Tenancy.SchoolYear.Sequence))!
            .GetColumnName(Microsoft.EntityFrameworkCore.Metadata.StoreObjectIdentifier.Table("year", "public")));
        Assert.Equal(30, year.FindProperty(nameof(SchoolsNet.Domain.Tenancy.SchoolYear.Name))!.GetMaxLength());
        Assert.Contains(year.GetForeignKeys(), foreignKey =>
            foreignKey.PrincipalEntityType.ClrType == typeof(SchoolsNet.Domain.Tenancy.Country)
            && foreignKey.DeleteBehavior == DeleteBehavior.Restrict);
    }

    [Fact]
    public void School_context_has_ef_migrations()
    {
        using var db = new SchoolDbContext(
            new DbContextOptionsBuilder<SchoolDbContext>()
                .UseNpgsql("Host=localhost;Database=school_oak;Username=x;Password=x")
                .Options);

        Assert.NotEmpty(db.Database.GetMigrations());
        Assert.Contains(db.Database.GetMigrations(), name => name.Contains("PupilYearId"));

        var pupil = db.Model.FindEntityType(typeof(SchoolsNet.Domain.People.Pupil));
        Assert.NotNull(pupil);
        Assert.Equal(typeof(Guid?), pupil.FindProperty(nameof(SchoolsNet.Domain.People.Pupil.YearId))!.ClrType);
        Assert.Equal(
            "YearId",
            pupil.FindProperty(nameof(SchoolsNet.Domain.People.Pupil.YearId))!
                .GetColumnName(Microsoft.EntityFrameworkCore.Metadata.StoreObjectIdentifier.Table("pupils", "public")));
        Assert.Null(pupil.FindProperty(nameof(SchoolsNet.Domain.People.Pupil.YearGroup)));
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
