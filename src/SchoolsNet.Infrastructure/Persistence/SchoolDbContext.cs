using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.Identity;
using SchoolsNet.Domain.Modules;
using SchoolsNet.Domain.People;

namespace SchoolsNet.Infrastructure.Persistence;

public sealed class SchoolDbContext : DbContext
{
    public SchoolDbContext(DbContextOptions<SchoolDbContext> options) : base(options)
    {
    }

    public DbSet<UserAccount> Users => Set<UserAccount>();

    public DbSet<SchoolRole> Roles => Set<SchoolRole>();

    public DbSet<UserRoleAssignment> UserRoles => Set<UserRoleAssignment>();

    public DbSet<Invite> Invites => Set<Invite>();

    public DbSet<IdpConfig> IdpConfigs => Set<IdpConfig>();

    public DbSet<Pupil> Pupils => Set<Pupil>();

    public DbSet<Contact> Contacts => Set<Contact>();

    public DbSet<PupilContactLink> PupilContactLinks => Set<PupilContactLink>();

    public DbSet<StaffMember> Staff => Set<StaffMember>();

    public DbSet<ModuleRegistration> Modules => Set<ModuleRegistration>();

    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("public");

        modelBuilder.Entity<UserAccount>(b =>
        {
            b.ToTable("users");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.Email).HasMaxLength(320).IsRequired();
            b.HasIndex(x => x.Email).IsUnique();
            b.Property(x => x.PasswordHash).HasMaxLength(500);
            b.Property(x => x.DisplayName).HasMaxLength(200).IsRequired();
            b.Property(x => x.PreferredLanguage).HasMaxLength(8).IsRequired();
            b.Property(x => x.IsLockedOut).IsRequired();
            b.Property(x => x.FailedLoginCount).IsRequired();
            b.Property(x => x.LockoutEnd);
            b.Property(x => x.LastLoginAt);
            b.Property(x => x.CreatedAt).IsRequired();
            b.Property(x => x.DeletedAt);
            b.Ignore(x => x.IsDeleted);
            b.Ignore(x => x.DomainEvents);
            b.HasQueryFilter(x => x.DeletedAt == null);
            b.UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<SchoolRole>(b =>
        {
            b.ToTable("roles");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.Name).HasMaxLength(100).IsRequired();
            b.HasIndex(x => x.Name).IsUnique();
            b.Property(x => x.Description).HasMaxLength(500).IsRequired();
            b.UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<UserRoleAssignment>(b =>
        {
            b.ToTable("user_roles");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.UserId).IsRequired();
            b.Property(x => x.RoleId).IsRequired();
            b.HasIndex(x => new { x.UserId, x.RoleId }).IsUnique();
            b.HasOne<UserAccount>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne<SchoolRole>().WithMany().HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Cascade);
            b.UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<Invite>(b =>
        {
            b.ToTable("invites");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.Email).HasMaxLength(320).IsRequired();
            b.Property(x => x.TokenHash).HasMaxLength(128).IsRequired();
            b.HasIndex(x => x.TokenHash).IsUnique();
            b.Property(x => x.RoleId).IsRequired();
            b.Property(x => x.ExpiresAt).IsRequired();
            b.Property(x => x.AcceptedAt);
            b.Property(x => x.CreatedByUserId).IsRequired();
            b.Property(x => x.CreatedAt).IsRequired();
            b.Ignore(x => x.IsExpired);
            b.Ignore(x => x.IsPending);
            b.Ignore(x => x.DomainEvents);
            b.UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<IdpConfig>(b =>
        {
            b.ToTable("idp_configs");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.ProviderType).HasConversion<string>().HasMaxLength(32);
            b.Property(x => x.Name).HasMaxLength(200).IsRequired();
            b.Property(x => x.Authority).HasMaxLength(500);
            b.Property(x => x.ClientId).HasMaxLength(200);
            b.Property(x => x.ClientSecret).HasMaxLength(500);
            b.Property(x => x.BackchannelAuthority).HasMaxLength(500);
            b.Property(x => x.MetadataXml);
            b.Property(x => x.MetadataUrl).HasMaxLength(500);
            b.Property(x => x.IsEnabled).IsRequired();
            b.Property(x => x.CreatedAt).IsRequired();
            b.UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<Pupil>(b =>
        {
            b.ToTable("pupils");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.OwnsOne(x => x.Name, MapPersonName);
            b.Navigation(x => x.Name).IsRequired();
            b.Property(x => x.DateOfBirth);
            b.Property(x => x.Upn).HasMaxLength(20);
            b.Property(x => x.YearGroup).HasMaxLength(32);
            b.Property(x => x.RegistrationGroup).HasMaxLength(32);
            b.Property(x => x.Status).HasMaxLength(32).IsRequired();
            b.Property(x => x.SendFlags).HasMaxLength(500);
            b.Property(x => x.SafeguardingNotes).HasMaxLength(4000);
            b.Property(x => x.CreatedAt).IsRequired();
            b.Property(x => x.UpdatedAt).IsRequired();
            b.Property(x => x.DeletedAt);
            b.Ignore(x => x.IsDeleted);
            b.Ignore(x => x.DomainEvents);
            b.HasQueryFilter(x => x.DeletedAt == null);
            b.UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<Contact>(b =>
        {
            b.ToTable("contacts");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.OwnsOne(x => x.Name, MapPersonName);
            b.Navigation(x => x.Name).IsRequired();
            b.Property(x => x.Email).HasMaxLength(320);
            b.Property(x => x.Phone).HasMaxLength(40);
            b.Property(x => x.CreatedAt).IsRequired();
            b.Property(x => x.DeletedAt);
            b.Ignore(x => x.IsDeleted);
            b.Ignore(x => x.DomainEvents);
            b.HasQueryFilter(x => x.DeletedAt == null);
            b.UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<PupilContactLink>(b =>
        {
            b.ToTable("pupil_contact_links");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.PupilId).IsRequired();
            b.Property(x => x.ContactId).IsRequired();
            b.Property(x => x.Relationship).HasMaxLength(100).IsRequired();
            b.Property(x => x.Priority).IsRequired();
            b.Property(x => x.HasParentalResponsibility).IsRequired();
            b.HasIndex(x => new { x.PupilId, x.ContactId }).IsUnique();
            b.HasOne<Pupil>().WithMany().HasForeignKey(x => x.PupilId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne<Contact>().WithMany().HasForeignKey(x => x.ContactId).OnDelete(DeleteBehavior.Cascade);
            b.UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<StaffMember>(b =>
        {
            b.ToTable("staff");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.OwnsOne(x => x.Name, MapPersonName);
            b.Navigation(x => x.Name).IsRequired();
            b.Property(x => x.Email).HasMaxLength(320);
            b.Property(x => x.UserAccountId);
            b.Property(x => x.StaffCode).HasMaxLength(40);
            b.Property(x => x.StartDate);
            b.Property(x => x.EmploymentStatus).HasMaxLength(32).IsRequired();
            b.Property(x => x.CreatedAt).IsRequired();
            b.Property(x => x.DeletedAt);
            b.Ignore(x => x.IsDeleted);
            b.Ignore(x => x.DomainEvents);
            b.HasQueryFilter(x => x.DeletedAt == null);
            b.UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<ModuleRegistration>(b =>
        {
            b.ToTable("modules");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.ModuleId).HasMaxLength(100).IsRequired();
            b.HasIndex(x => x.ModuleId).IsUnique();
            b.Property(x => x.Title).HasMaxLength(200).IsRequired();
            b.Property(x => x.IsEnabled).IsRequired();
            b.UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<AuditEvent>(b =>
        {
            b.ToTable("audit_events");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.ActorUserId);
            b.Property(x => x.ActorEmail).HasMaxLength(320);
            b.Property(x => x.Action).HasMaxLength(100).IsRequired();
            b.Property(x => x.EntityType).HasMaxLength(100).IsRequired();
            b.Property(x => x.EntityId);
            b.Property(x => x.Summary).HasMaxLength(1000).IsRequired();
            b.Property(x => x.OccurredAt).IsRequired();
            b.Property(x => x.MetadataJson);
            b.HasIndex(x => x.OccurredAt);
            b.UsePropertyAccessMode(PropertyAccessMode.Field);
        });
    }

    private static void MapPersonName<TEntity>(OwnedNavigationBuilder<TEntity, PersonName> name)
        where TEntity : class
    {
        name.Property(n => n.GivenName).HasColumnName("GivenName").HasMaxLength(100).IsRequired();
        name.Property(n => n.FamilyName).HasColumnName("FamilyName").HasMaxLength(100).IsRequired();
        name.Property(n => n.PreferredName).HasColumnName("PreferredName").HasMaxLength(100);
    }
}
