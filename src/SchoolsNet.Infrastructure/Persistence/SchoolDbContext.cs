using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SchoolsNet.Domain.Attendance;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.Behaviour;
using SchoolsNet.Domain.Identity;
using SchoolsNet.Domain.Modules;
using SchoolsNet.Domain.Organisation;
using SchoolsNet.Domain.People;
using SchoolsNet.Domain.Safeguarding;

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

    public DbSet<TeachingGroup> TeachingGroups => Set<TeachingGroup>();

    public DbSet<GroupMembership> GroupMemberships => Set<GroupMembership>();

    public DbSet<AttendanceCode> AttendanceCodes => Set<AttendanceCode>();

    public DbSet<AttendanceRegister> AttendanceRegisters => Set<AttendanceRegister>();

    public DbSet<AttendanceMark> AttendanceMarks => Set<AttendanceMark>();

    public DbSet<BehaviourIncident> BehaviourIncidents => Set<BehaviourIncident>();

    public DbSet<BehaviourInvolvement> BehaviourInvolvements => Set<BehaviourInvolvement>();

    public DbSet<BehaviourOutcome> BehaviourOutcomes => Set<BehaviourOutcome>();

    public DbSet<SendPlan> SendPlans => Set<SendPlan>();

    public DbSet<SafeguardingConcern> SafeguardingConcerns => Set<SafeguardingConcern>();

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

        modelBuilder.Entity<TeachingGroup>(b =>
        {
            b.ToTable("teaching_groups");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.Name).HasMaxLength(120).IsRequired();
            b.Property(x => x.Code).HasMaxLength(32).IsRequired();
            b.HasIndex(x => x.Code).IsUnique();
            b.Property(x => x.YearGroup).HasMaxLength(32);
            b.Property(x => x.GroupType).HasMaxLength(32).IsRequired();
            b.Property(x => x.CreatedAt).IsRequired();
            b.Ignore(x => x.DomainEvents);
            b.UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<GroupMembership>(b =>
        {
            b.ToTable("group_memberships");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.TeachingGroupId).IsRequired();
            b.Property(x => x.PupilId).IsRequired();
            b.Property(x => x.JoinedAt).IsRequired();
            b.HasIndex(x => new { x.TeachingGroupId, x.PupilId }).IsUnique();
            b.HasOne<TeachingGroup>().WithMany().HasForeignKey(x => x.TeachingGroupId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne<Pupil>().WithMany().HasForeignKey(x => x.PupilId).OnDelete(DeleteBehavior.Cascade);
            b.UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<AttendanceCode>(b =>
        {
            b.ToTable("attendance_codes");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.Code).HasMaxLength(8).IsRequired();
            b.HasIndex(x => x.Code).IsUnique();
            b.Property(x => x.Description).HasMaxLength(200).IsRequired();
            b.Property(x => x.StatisticalMeaning).HasMaxLength(64).IsRequired();
            b.Ignore(x => x.CountsAsPresent);
            b.Ignore(x => x.CountsAsPossible);
            b.UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<AttendanceRegister>(b =>
        {
            b.ToTable("attendance_registers");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.TeachingGroupId).IsRequired();
            b.Property(x => x.SessionDate).IsRequired();
            b.Property(x => x.Session).HasMaxLength(8).IsRequired();
            b.Property(x => x.Status).HasMaxLength(16).IsRequired();
            b.Property(x => x.TakenByUserId).IsRequired();
            b.Property(x => x.TakenAt);
            b.Property(x => x.CreatedAt).IsRequired();
            b.Property(x => x.UpdatedAt).IsRequired();
            b.HasIndex(x => new { x.TeachingGroupId, x.SessionDate, x.Session }).IsUnique();
            b.HasOne<TeachingGroup>().WithMany().HasForeignKey(x => x.TeachingGroupId).OnDelete(DeleteBehavior.Restrict);
            b.Ignore(x => x.Marks);
            b.Ignore(x => x.DomainEvents);
            b.UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<AttendanceMark>(b =>
        {
            b.ToTable("attendance_marks");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.RegisterId).IsRequired();
            b.Property(x => x.PupilId).IsRequired();
            b.Property(x => x.Code).HasMaxLength(8).IsRequired();
            b.Property(x => x.Notes).HasMaxLength(500);
            b.Property(x => x.MarkedAt).IsRequired();
            b.Property(x => x.MarkedByUserId).IsRequired();
            b.Property(x => x.LastAmendedAt);
            b.Property(x => x.LastAmendedByUserId);
            b.HasIndex(x => new { x.RegisterId, x.PupilId }).IsUnique();
            b.HasOne<AttendanceRegister>().WithMany().HasForeignKey(x => x.RegisterId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne<Pupil>().WithMany().HasForeignKey(x => x.PupilId).OnDelete(DeleteBehavior.Restrict);
            b.UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<BehaviourIncident>(b =>
        {
            b.ToTable("behaviour_incidents");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.OccurredAt).IsRequired();
            b.Property(x => x.Location).HasMaxLength(200).IsRequired();
            b.Property(x => x.Category).HasMaxLength(100).IsRequired();
            b.Property(x => x.Description).HasMaxLength(4000).IsRequired();
            b.Property(x => x.Status).HasMaxLength(16).IsRequired();
            b.Property(x => x.RecordedByUserId).IsRequired();
            b.Property(x => x.LinkedSafeguardingConcernId);
            b.Property(x => x.CreatedAt).IsRequired();
            b.Property(x => x.UpdatedAt).IsRequired();
            b.HasIndex(x => x.OccurredAt);
            b.Ignore(x => x.Involvements);
            b.Ignore(x => x.Outcomes);
            b.Ignore(x => x.DomainEvents);
            b.UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<BehaviourInvolvement>(b =>
        {
            b.ToTable("behaviour_involvements");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.IncidentId).IsRequired();
            b.Property(x => x.PupilId).IsRequired();
            b.Property(x => x.Role).HasMaxLength(32).IsRequired();
            b.HasIndex(x => new { x.IncidentId, x.PupilId }).IsUnique();
            b.HasOne<BehaviourIncident>().WithMany().HasForeignKey(x => x.IncidentId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne<Pupil>().WithMany().HasForeignKey(x => x.PupilId).OnDelete(DeleteBehavior.Restrict);
            b.UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<BehaviourOutcome>(b =>
        {
            b.ToTable("behaviour_outcomes");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.IncidentId).IsRequired();
            b.Property(x => x.Action).HasMaxLength(200).IsRequired();
            b.Property(x => x.Sanction).HasMaxLength(200);
            b.Property(x => x.Notes).HasMaxLength(2000);
            b.Property(x => x.RecordedByUserId).IsRequired();
            b.Property(x => x.RecordedAt).IsRequired();
            b.HasOne<BehaviourIncident>().WithMany().HasForeignKey(x => x.IncidentId).OnDelete(DeleteBehavior.Cascade);
            b.UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<SendPlan>(b =>
        {
            b.ToTable("send_plans");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.PupilId).IsRequired();
            b.Property(x => x.PlanType).HasMaxLength(32).IsRequired();
            b.Property(x => x.Summary).HasMaxLength(2000).IsRequired();
            b.Property(x => x.Status).HasMaxLength(16).IsRequired();
            b.Property(x => x.ReviewDate);
            b.Property(x => x.CreatedAt).IsRequired();
            b.Property(x => x.UpdatedAt).IsRequired();
            b.HasIndex(x => x.PupilId);
            b.HasOne<Pupil>().WithMany().HasForeignKey(x => x.PupilId).OnDelete(DeleteBehavior.Cascade);
            b.Ignore(x => x.DomainEvents);
            b.UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<SafeguardingConcern>(b =>
        {
            b.ToTable("safeguarding_concerns");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.PupilId).IsRequired();
            b.Property(x => x.OccurredAt).IsRequired();
            b.Property(x => x.Category).HasMaxLength(100).IsRequired();
            b.Property(x => x.Notes).HasMaxLength(4000).IsRequired();
            b.Property(x => x.Status).HasMaxLength(16).IsRequired();
            b.Property(x => x.RecordedByUserId).IsRequired();
            b.Property(x => x.LinkedIncidentId);
            b.Property(x => x.CreatedAt).IsRequired();
            b.Property(x => x.UpdatedAt).IsRequired();
            b.HasIndex(x => x.PupilId);
            b.HasOne<Pupil>().WithMany().HasForeignKey(x => x.PupilId).OnDelete(DeleteBehavior.Cascade);
            b.Ignore(x => x.DomainEvents);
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
