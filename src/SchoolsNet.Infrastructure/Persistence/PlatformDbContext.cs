using Microsoft.EntityFrameworkCore;
using SchoolsNet.Domain.Tenancy;

namespace SchoolsNet.Infrastructure.Persistence;

public sealed class PlatformDbContext : DbContext
{
    public PlatformDbContext(DbContextOptions<PlatformDbContext> options) : base(options)
    {
    }

    public DbSet<Tenant> Tenants => Set<Tenant>();

    public DbSet<Mat> Mats => Set<Mat>();

    public DbSet<Country> Countries => Set<Country>();

    public DbSet<Language> Languages => Set<Language>();

    public DbSet<SchoolYear> SchoolYears => Set<SchoolYear>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("public");

        modelBuilder.Entity<Tenant>(b =>
        {
            b.ToTable("tenants");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();

            b.Property(x => x.Slug)
                .HasConversion(
                    slug => slug.Value,
                    value => TenantSlug.Create(value))
                .HasMaxLength(63)
                .IsRequired();
            b.HasIndex(x => x.Slug).IsUnique();

            b.Property(x => x.Name).HasMaxLength(200).IsRequired();
            b.Property(x => x.DatabaseName).HasMaxLength(63).IsRequired();
            b.HasIndex(x => x.DatabaseName).IsUnique();

            b.Property(x => x.Urn).HasMaxLength(20);
            b.Property(x => x.LaEstab).HasMaxLength(20);
            b.Property(x => x.Phase).HasConversion<string>().HasMaxLength(32);
            b.Property(x => x.Status).HasConversion<string>().HasMaxLength(32);
            b.Property(x => x.DefaultLanguage).HasMaxLength(8).IsRequired();
            b.Property(x => x.CountryId);
            b.Property(x => x.MatId);
            b.Property(x => x.CreatedAt).IsRequired();
            b.Property(x => x.DeletedAt);

            b.Ignore(x => x.IsDeleted);
            b.Ignore(x => x.DomainEvents);

            b.HasOne<Mat>()
                .WithMany()
                .HasForeignKey(x => x.MatId)
                .OnDelete(DeleteBehavior.SetNull);

            b.HasOne<Country>()
                .WithMany()
                .HasForeignKey(x => x.CountryId)
                .OnDelete(DeleteBehavior.Restrict);

            b.HasQueryFilter(x => x.DeletedAt == null);
            b.UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<Mat>(b =>
        {
            b.ToTable("mats");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();

            b.Property(x => x.Name).HasMaxLength(200).IsRequired();
            b.Property(x => x.Slug).HasMaxLength(63).IsRequired();
            b.HasIndex(x => x.Slug).IsUnique();
            b.Property(x => x.CreatedAt).IsRequired();
            b.Property(x => x.DeletedAt);

            b.Ignore(x => x.IsDeleted);
            b.Ignore(x => x.DomainEvents);

            b.HasQueryFilter(x => x.DeletedAt == null);
            b.UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<Country>(b =>
        {
            b.ToTable("countries");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();

            b.Property(x => x.Name).HasMaxLength(Country.NameMaxLength).IsRequired();
            b.Property(x => x.CountryCode).IsRequired();
            b.HasIndex(x => x.Name)
                .IsUnique()
                .HasFilter("\"DeletedAt\" IS NULL");
            b.Property(x => x.CreatedAt).IsRequired();
            b.Property(x => x.DeletedAt);

            b.Ignore(x => x.IsDeleted);
            b.Ignore(x => x.DomainEvents);

            b.HasQueryFilter(x => x.DeletedAt == null);
            b.UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<Language>(b =>
        {
            b.ToTable("language");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();

            b.Property(x => x.CountryId).IsRequired();
            b.Property(x => x.Name).HasMaxLength(Language.NameMaxLength).IsRequired();
            b.Property(x => x.CultureCode).HasMaxLength(8).IsRequired();
            b.Property(x => x.CreatedAt).IsRequired();
            b.Property(x => x.DeletedAt);

            b.Ignore(x => x.IsDeleted);
            b.Ignore(x => x.DomainEvents);

            b.HasOne<Country>()
                .WithMany()
                .HasForeignKey(x => x.CountryId)
                .OnDelete(DeleteBehavior.Restrict);

            b.HasQueryFilter(x => x.DeletedAt == null);
            b.UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<SchoolYear>(b =>
        {
            b.ToTable("year");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasColumnName("YearId").ValueGeneratedNever();

            b.Property(x => x.CountryId).IsRequired();
            b.Property(x => x.Name).HasMaxLength(SchoolYear.NameMaxLength).IsRequired();
            b.Property(x => x.Sequence).HasColumnName("sequence").IsRequired();
            b.Property(x => x.CreatedAt).IsRequired();
            b.Property(x => x.DeletedAt);

            b.HasIndex(x => new { x.CountryId, x.Name })
                .IsUnique()
                .HasFilter("\"DeletedAt\" IS NULL");
            b.HasIndex(x => new { x.CountryId, x.Sequence })
                .IsUnique()
                .HasFilter("\"DeletedAt\" IS NULL");

            b.Ignore(x => x.IsDeleted);
            b.Ignore(x => x.DomainEvents);

            b.HasOne<Country>()
                .WithMany()
                .HasForeignKey(x => x.CountryId)
                .OnDelete(DeleteBehavior.Restrict);

            b.HasQueryFilter(x => x.DeletedAt == null);
            b.UsePropertyAccessMode(PropertyAccessMode.Field);
        });
    }
}
