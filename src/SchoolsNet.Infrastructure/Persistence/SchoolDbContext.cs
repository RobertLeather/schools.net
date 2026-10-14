using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SchoolsNet.Domain.Analytics;
using SchoolsNet.Domain.Assessments;
using SchoolsNet.Domain.Attendance;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.Behaviour;
using SchoolsNet.Domain.Communicate;
using SchoolsNet.Domain.Events;
using SchoolsNet.Domain.Exams;
using SchoolsNet.Domain.Observe;
using SchoolsNet.Domain.Identity;
using SchoolsNet.Domain.Meals;
using SchoolsNet.Domain.Modules;
using SchoolsNet.Domain.Organisation;
using SchoolsNet.Domain.People;
using SchoolsNet.Domain.Progress;
using SchoolsNet.Domain.Reporting;
using SchoolsNet.Domain.Safeguarding;
using SchoolsNet.Domain.Tracker;
using SchoolsNet.Domain.Statutory;
using SchoolsNet.Domain.Transfers;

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

    public DbSet<PupilMealEligibility> MealEligibilities => Set<PupilMealEligibility>();

    public DbSet<MealRegister> MealRegisters => Set<MealRegister>();

    public DbSet<MealChoiceEntry> MealChoices => Set<MealChoiceEntry>();

    public DbSet<CensusReturn> CensusReturns => Set<CensusReturn>();

    public DbSet<CensusMember> CensusMembers => Set<CensusMember>();

    public DbSet<CensusOverride> CensusOverrides => Set<CensusOverride>();

    public DbSet<CensusValidationIssue> CensusValidationIssues => Set<CensusValidationIssue>();

    public DbSet<StatutoryAssessmentResult> StatutoryAssessments => Set<StatutoryAssessmentResult>();

    public DbSet<AssessmentSubmission> AssessmentSubmissions => Set<AssessmentSubmission>();

    public DbSet<AssessmentSubmissionItem> AssessmentSubmissionItems => Set<AssessmentSubmissionItem>();

    public DbSet<AssessmentValidationIssue> AssessmentValidationIssues => Set<AssessmentValidationIssue>();

    public DbSet<CtfExport> CtfExports => Set<CtfExport>();

    public DbSet<CtfImport> CtfImports => Set<CtfImport>();

    public DbSet<CtfConflict> CtfConflicts => Set<CtfConflict>();

    public DbSet<S2STransfer> S2STransfers => Set<S2STransfer>();

    public DbSet<ReportRun> ReportRuns => Set<ReportRun>();

    public DbSet<TrackerJudgement> TrackerJudgements => Set<TrackerJudgement>();

    public DbSet<ProgressRecord> ProgressRecords => Set<ProgressRecord>();

    public DbSet<AnalyticsIntervention> AnalyticsInterventions => Set<AnalyticsIntervention>();

    public DbSet<SefEvidence> SefEvidenceNotes => Set<SefEvidence>();

    public DbSet<ExamEntry> ExamEntries => Set<ExamEntry>();

    public DbSet<CommunicationMessage> CommunicationMessages => Set<CommunicationMessage>();

    public DbSet<CommunicationRecipient> CommunicationRecipients => Set<CommunicationRecipient>();

    public DbSet<CustomRecipientList> CustomRecipientLists => Set<CustomRecipientList>();

    public DbSet<CustomRecipientMember> CustomRecipientMembers => Set<CustomRecipientMember>();

    public DbSet<SchoolEvent> SchoolEvents => Set<SchoolEvent>();

    public DbSet<EventAssignment> EventAssignments => Set<EventAssignment>();

    public DbSet<ImprovementPriority> ImprovementPriorities => Set<ImprovementPriority>();

    public DbSet<LessonObservation> LessonObservations => Set<LessonObservation>();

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
            b.Property(x => x.PreferredTheme).HasMaxLength(8).IsRequired();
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
            b.Property(x => x.YearId).HasColumnName("YearId");
            b.Ignore(x => x.YearGroup);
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

        modelBuilder.Entity<PupilMealEligibility>(b =>
        {
            b.ToTable("meal_eligibilities");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.PupilId).IsRequired();
            b.HasIndex(x => x.PupilId).IsUnique();
            b.Property(x => x.Status).HasMaxLength(16).IsRequired();
            b.Property(x => x.DefaultChoice).HasMaxLength(16).IsRequired();
            b.Property(x => x.EvidenceNotes).HasMaxLength(2000);
            b.Property(x => x.EffectiveFrom).IsRequired();
            b.Property(x => x.EffectiveTo);
            b.Property(x => x.UpdatedByUserId).IsRequired();
            b.Property(x => x.UpdatedAt).IsRequired();
            b.HasOne<Pupil>().WithMany().HasForeignKey(x => x.PupilId).OnDelete(DeleteBehavior.Cascade);
            b.Ignore(x => x.DomainEvents);
            b.UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<MealRegister>(b =>
        {
            b.ToTable("meal_registers");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.ServiceDate).IsRequired();
            b.HasIndex(x => x.ServiceDate).IsUnique();
            b.Property(x => x.Status).HasMaxLength(16).IsRequired();
            b.Property(x => x.TakenByUserId).IsRequired();
            b.Property(x => x.TakenAt);
            b.Property(x => x.CreatedAt).IsRequired();
            b.Property(x => x.UpdatedAt).IsRequired();
            b.Ignore(x => x.Choices);
            b.Ignore(x => x.DomainEvents);
            b.UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<MealChoiceEntry>(b =>
        {
            b.ToTable("meal_choices");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.RegisterId).IsRequired();
            b.Property(x => x.PupilId).IsRequired();
            b.Property(x => x.Choice).HasMaxLength(16).IsRequired();
            b.Property(x => x.IsException).IsRequired();
            b.Property(x => x.Notes).HasMaxLength(500);
            b.Property(x => x.RecordedByUserId).IsRequired();
            b.Property(x => x.RecordedAt).IsRequired();
            b.HasIndex(x => new { x.RegisterId, x.PupilId }).IsUnique();
            b.HasOne<MealRegister>().WithMany().HasForeignKey(x => x.RegisterId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne<Pupil>().WithMany().HasForeignKey(x => x.PupilId).OnDelete(DeleteBehavior.Restrict);
            b.UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<CensusReturn>(b =>
        {
            b.ToTable("census_returns");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.ReturnType).HasMaxLength(32).IsRequired();
            b.Property(x => x.AcademicYear).HasMaxLength(16).IsRequired();
            b.Property(x => x.CensusDate).IsRequired();
            b.Property(x => x.Status).HasMaxLength(32).IsRequired();
            b.Property(x => x.CreatedByUserId).IsRequired();
            b.Property(x => x.CreatedAt).IsRequired();
            b.Property(x => x.CollectedAt);
            b.Property(x => x.ValidatedAt);
            b.Property(x => x.SubmittedAt);
            b.Property(x => x.SubmittedByUserId);
            b.Property(x => x.SubmissionArtefact);
            b.Ignore(x => x.Members);
            b.Ignore(x => x.Overrides);
            b.Ignore(x => x.Issues);
            b.Ignore(x => x.DomainEvents);
            b.UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<CensusMember>(b =>
        {
            b.ToTable("census_members");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.CensusReturnId).IsRequired();
            b.Property(x => x.SourceEntityType).HasMaxLength(16).IsRequired();
            b.Property(x => x.SourceEntityId).IsRequired();
            b.Property(x => x.GivenName).HasMaxLength(100).IsRequired();
            b.Property(x => x.FamilyName).HasMaxLength(100).IsRequired();
            b.Property(x => x.Upn).HasMaxLength(20);
            b.Property(x => x.DateOfBirth).HasMaxLength(16);
            b.Property(x => x.YearGroup).HasMaxLength(32);
            b.Property(x => x.RegistrationGroup).HasMaxLength(32);
            b.Property(x => x.Status).HasMaxLength(32);
            b.Property(x => x.FsmEligibility).HasMaxLength(16);
            b.Property(x => x.SessionsPossible).HasMaxLength(16);
            b.Property(x => x.SessionsAttended).HasMaxLength(16);
            b.Property(x => x.SendProvision).HasMaxLength(64);
            b.Property(x => x.StaffCode).HasMaxLength(40);
            b.Property(x => x.StartDate).HasMaxLength(16);
            b.Property(x => x.EmploymentStatus).HasMaxLength(32);
            b.Property(x => x.Email).HasMaxLength(320);
            b.HasIndex(x => x.CensusReturnId);
            b.HasOne<CensusReturn>().WithMany().HasForeignKey(x => x.CensusReturnId).OnDelete(DeleteBehavior.Cascade);
            b.UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<CensusOverride>(b =>
        {
            b.ToTable("census_overrides");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.CensusReturnId).IsRequired();
            b.Property(x => x.MemberId).IsRequired();
            b.Property(x => x.FieldName).HasMaxLength(64).IsRequired();
            b.Property(x => x.PreviousValue).HasMaxLength(500);
            b.Property(x => x.OverrideValue).HasMaxLength(500);
            b.Property(x => x.Reason).HasMaxLength(1000).IsRequired();
            b.Property(x => x.RecordedByUserId).IsRequired();
            b.Property(x => x.RecordedAt).IsRequired();
            b.HasOne<CensusReturn>().WithMany().HasForeignKey(x => x.CensusReturnId).OnDelete(DeleteBehavior.Cascade);
            b.UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<CensusValidationIssue>(b =>
        {
            b.ToTable("census_validation_issues");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.CensusReturnId).IsRequired();
            b.Property(x => x.MemberId);
            b.Property(x => x.Code).HasMaxLength(64).IsRequired();
            b.Property(x => x.Severity).HasMaxLength(16).IsRequired();
            b.Property(x => x.Message).HasMaxLength(1000).IsRequired();
            b.Property(x => x.FieldName).HasMaxLength(64);
            b.HasOne<CensusReturn>().WithMany().HasForeignKey(x => x.CensusReturnId).OnDelete(DeleteBehavior.Cascade);
            b.UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<StatutoryAssessmentResult>(b =>
        {
            b.ToTable("statutory_assessments");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.PupilId).IsRequired();
            b.Property(x => x.AssessmentType).HasMaxLength(16).IsRequired();
            b.Property(x => x.Subject).HasMaxLength(64).IsRequired();
            b.Property(x => x.AcademicYear).HasMaxLength(16).IsRequired();
            b.Property(x => x.Result).HasMaxLength(32).IsRequired();
            b.Property(x => x.ResultDate).IsRequired();
            b.Property(x => x.RecordedByUserId).IsRequired();
            b.Property(x => x.RecordedAt).IsRequired();
            b.Property(x => x.UpdatedAt).IsRequired();
            b.HasIndex(x => new { x.PupilId, x.AssessmentType, x.Subject, x.AcademicYear }).IsUnique();
            b.HasOne<Pupil>().WithMany().HasForeignKey(x => x.PupilId).OnDelete(DeleteBehavior.Cascade);
            b.Ignore(x => x.DomainEvents);
            b.UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<AssessmentSubmission>(b =>
        {
            b.ToTable("assessment_submissions");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.AssessmentType).HasMaxLength(16).IsRequired();
            b.Property(x => x.AcademicYear).HasMaxLength(16).IsRequired();
            b.Property(x => x.Status).HasMaxLength(32).IsRequired();
            b.Property(x => x.CreatedByUserId).IsRequired();
            b.Property(x => x.CreatedAt).IsRequired();
            b.Property(x => x.ValidatedAt);
            b.Property(x => x.SubmittedAt);
            b.Property(x => x.SubmittedByUserId);
            b.Property(x => x.SubmissionArtefact);
            b.Ignore(x => x.Items);
            b.Ignore(x => x.Issues);
            b.Ignore(x => x.DomainEvents);
            b.UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<AssessmentSubmissionItem>(b =>
        {
            b.ToTable("assessment_submission_items");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.SubmissionId).IsRequired();
            b.Property(x => x.ResultId).IsRequired();
            b.HasIndex(x => new { x.SubmissionId, x.ResultId }).IsUnique();
            b.HasOne<AssessmentSubmission>().WithMany().HasForeignKey(x => x.SubmissionId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne<StatutoryAssessmentResult>().WithMany().HasForeignKey(x => x.ResultId).OnDelete(DeleteBehavior.Restrict);
            b.UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<AssessmentValidationIssue>(b =>
        {
            b.ToTable("assessment_validation_issues");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.SubmissionId).IsRequired();
            b.Property(x => x.ResultId);
            b.Property(x => x.Code).HasMaxLength(64).IsRequired();
            b.Property(x => x.Severity).HasMaxLength(16).IsRequired();
            b.Property(x => x.Message).HasMaxLength(1000).IsRequired();
            b.HasOne<AssessmentSubmission>().WithMany().HasForeignKey(x => x.SubmissionId).OnDelete(DeleteBehavior.Cascade);
            b.UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<CtfExport>(b =>
        {
            b.ToTable("ctf_exports");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.FileName).HasMaxLength(200).IsRequired();
            b.Property(x => x.Xml).IsRequired();
            b.Property(x => x.PupilIdsCsv).IsRequired();
            b.Property(x => x.PupilCount).IsRequired();
            b.Property(x => x.GeneratedByUserId).IsRequired();
            b.Property(x => x.GeneratedAt).IsRequired();
            b.Ignore(x => x.PupilIds);
            b.Ignore(x => x.DomainEvents);
            b.UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<CtfImport>(b =>
        {
            b.ToTable("ctf_imports");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.FileName).HasMaxLength(200).IsRequired();
            b.Property(x => x.SourceXml).IsRequired();
            b.Property(x => x.Status).HasMaxLength(40).IsRequired();
            b.Property(x => x.CreatedCount).IsRequired();
            b.Property(x => x.UpdatedCount).IsRequired();
            b.Property(x => x.SkippedCount).IsRequired();
            b.Property(x => x.ImportedByUserId).IsRequired();
            b.Property(x => x.ImportedAt).IsRequired();
            b.Ignore(x => x.Conflicts);
            b.Ignore(x => x.DomainEvents);
            b.UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<CtfConflict>(b =>
        {
            b.ToTable("ctf_conflicts");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.ImportId).IsRequired();
            b.Property(x => x.ExistingPupilId);
            b.Property(x => x.IncomingUpn).HasMaxLength(20);
            b.Property(x => x.IncomingGivenName).HasMaxLength(100).IsRequired();
            b.Property(x => x.IncomingFamilyName).HasMaxLength(100).IsRequired();
            b.Property(x => x.IncomingDateOfBirth).HasMaxLength(16);
            b.Property(x => x.Reason).HasMaxLength(1000).IsRequired();
            b.Property(x => x.Resolution).HasMaxLength(16).IsRequired();
            b.Property(x => x.ResolvedByUserId);
            b.Property(x => x.ResolvedAt);
            b.HasOne<CtfImport>().WithMany().HasForeignKey(x => x.ImportId).OnDelete(DeleteBehavior.Cascade);
            b.UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<S2STransfer>(b =>
        {
            b.ToTable("s2s_transfers");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.CtfExportId).IsRequired();
            b.Property(x => x.Endpoint).HasMaxLength(500).IsRequired();
            b.Property(x => x.Status).HasMaxLength(16).IsRequired();
            b.Property(x => x.HttpStatusCode);
            b.Property(x => x.Summary).HasMaxLength(2000).IsRequired();
            b.Property(x => x.SentByUserId).IsRequired();
            b.Property(x => x.SentAt).IsRequired();
            b.HasOne<CtfExport>().WithMany().HasForeignKey(x => x.CtfExportId).OnDelete(DeleteBehavior.Restrict);
            b.Ignore(x => x.DomainEvents);
            b.UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<ReportRun>(b =>
        {
            b.ToTable("report_runs");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.ReportId).HasMaxLength(64).IsRequired();
            b.Property(x => x.Category).HasMaxLength(32).IsRequired();
            b.Property(x => x.PeriodFrom).IsRequired();
            b.Property(x => x.PeriodTo).IsRequired();
            b.Property(x => x.Format).HasMaxLength(16).IsRequired();
            b.Property(x => x.RowCount).IsRequired();
            b.Property(x => x.IncludedSensitiveFields).IsRequired();
            b.Property(x => x.RunByUserId).IsRequired();
            b.Property(x => x.RunAt).IsRequired();
            b.HasIndex(x => x.RunAt);
            b.Ignore(x => x.DomainEvents);
            b.UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<TrackerJudgement>(b =>
        {
            b.ToTable("tracker_judgements");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.PupilId).IsRequired();
            b.Property(x => x.Subject).HasMaxLength(32).IsRequired();
            b.Property(x => x.AcademicYear).HasMaxLength(16).IsRequired();
            b.Property(x => x.Term).HasMaxLength(16).IsRequired();
            b.Property(x => x.Outcome).HasMaxLength(32).IsRequired();
            b.Property(x => x.Source).HasMaxLength(16).IsRequired();
            b.Property(x => x.StatutoryResultId);
            b.Property(x => x.RecordedByUserId).IsRequired();
            b.Property(x => x.RecordedAt).IsRequired();
            b.Property(x => x.UpdatedAt).IsRequired();
            b.HasIndex(x => new { x.PupilId, x.Subject, x.AcademicYear, x.Term }).IsUnique();
            b.Ignore(x => x.DomainEvents);
            b.Ignore(x => x.IsGap);
            b.UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<ProgressRecord>(b =>
        {
            b.ToTable("progress_records");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.PupilId).IsRequired();
            b.Property(x => x.Subject).HasMaxLength(32).IsRequired();
            b.Property(x => x.AcademicYear).HasMaxLength(16).IsRequired();
            b.Property(x => x.Checkpoint).HasMaxLength(16).IsRequired();
            b.Property(x => x.KeyStage).HasMaxLength(8).IsRequired();
            b.Property(x => x.YearGroup).HasMaxLength(16).IsRequired();
            b.Property(x => x.CurrentGrade).HasMaxLength(8).IsRequired();
            b.Property(x => x.TargetGrade).HasMaxLength(8).IsRequired();
            b.Property(x => x.Effort).HasMaxLength(32).IsRequired();
            b.Property(x => x.RecordedByUserId).IsRequired();
            b.Property(x => x.RecordedAt).IsRequired();
            b.Property(x => x.UpdatedAt).IsRequired();
            b.HasIndex(x => new { x.PupilId, x.Subject, x.AcademicYear, x.Checkpoint }).IsUnique();
            b.Ignore(x => x.DomainEvents);
            b.Ignore(x => x.Status);
            b.Ignore(x => x.NeedsIntervention);
            b.UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<AnalyticsIntervention>(b =>
        {
            b.ToTable("analytics_interventions");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.PupilId).IsRequired();
            b.Property(x => x.Subject).HasMaxLength(32).IsRequired();
            b.Property(x => x.AcademicYear).HasMaxLength(16).IsRequired();
            b.Property(x => x.KeyStage).HasMaxLength(8).IsRequired();
            b.Property(x => x.Reason).HasMaxLength(500).IsRequired();
            b.Property(x => x.Action).HasMaxLength(1000).IsRequired();
            b.Property(x => x.Status).HasMaxLength(16).IsRequired();
            b.Property(x => x.OpenedByUserId).IsRequired();
            b.Property(x => x.OpenedAt).IsRequired();
            b.Property(x => x.ClosedByUserId);
            b.Property(x => x.ClosedAt);
            b.HasIndex(x => new { x.PupilId, x.Subject, x.AcademicYear })
                .IsUnique()
                .HasFilter("\"Status\" = 'open'");
            b.Ignore(x => x.DomainEvents);
            b.Ignore(x => x.IsOpen);
            b.UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<SefEvidence>(b =>
        {
            b.ToTable("sef_evidence");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.AcademicYear).HasMaxLength(16).IsRequired();
            b.Property(x => x.KeyStage).HasMaxLength(8).IsRequired();
            b.Property(x => x.Aspect).HasMaxLength(32).IsRequired();
            b.Property(x => x.Judgement).HasMaxLength(32).IsRequired();
            b.Property(x => x.Statement).HasMaxLength(2000).IsRequired();
            b.Property(x => x.RecordedByUserId).IsRequired();
            b.Property(x => x.RecordedAt).IsRequired();
            b.HasIndex(x => x.AcademicYear);
            b.Ignore(x => x.DomainEvents);
            b.UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<ExamEntry>(b =>
        {
            b.ToTable("exam_entries");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.PupilId).IsRequired();
            b.Property(x => x.Qualification).HasMaxLength(16).IsRequired();
            b.Property(x => x.Subject).HasMaxLength(32).IsRequired();
            b.Property(x => x.Series).HasMaxLength(16).IsRequired();
            b.Property(x => x.EntryCode).HasMaxLength(16).IsRequired();
            b.Property(x => x.KeyStage).HasMaxLength(8).IsRequired();
            b.Property(x => x.Status).HasMaxLength(16).IsRequired();
            b.Property(x => x.ResultGrade).HasMaxLength(8);
            b.Property(x => x.RecordedByUserId).IsRequired();
            b.Property(x => x.RecordedAt).IsRequired();
            b.Property(x => x.UpdatedAt).IsRequired();
            b.HasIndex(x => new { x.PupilId, x.Qualification, x.Subject, x.Series }).IsUnique();
            b.Ignore(x => x.DomainEvents);
            b.UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<CommunicationMessage>(b =>
        {
            b.ToTable("communication_messages");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.Channel).HasMaxLength(16).IsRequired();
            b.Property(x => x.Subject).HasMaxLength(200).IsRequired();
            b.Property(x => x.Body).HasMaxLength(4000).IsRequired();
            b.Property(x => x.AudienceType).HasMaxLength(16).IsRequired();
            b.Property(x => x.AudienceKey).HasMaxLength(64).IsRequired();
            b.Property(x => x.Status).HasMaxLength(16).IsRequired();
            b.Property(x => x.CreatedByUserId).IsRequired();
            b.Property(x => x.CreatedAt).IsRequired();
            b.Property(x => x.SentAt);
            b.HasIndex(x => x.CreatedAt);
            b.Ignore(x => x.Recipients);
            b.Ignore(x => x.DomainEvents);
            b.UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<CommunicationRecipient>(b =>
        {
            b.ToTable("communication_recipients");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.MessageId).IsRequired();
            b.Property(x => x.ContactId).IsRequired();
            b.Property(x => x.PupilId).IsRequired();
            b.Property(x => x.Address).HasMaxLength(320).IsRequired();
            b.Property(x => x.Status).HasMaxLength(16).IsRequired();
            b.Property(x => x.Detail).HasMaxLength(500);
            b.HasIndex(x => new { x.MessageId, x.ContactId, x.PupilId }).IsUnique();
            b.HasOne<CommunicationMessage>().WithMany().HasForeignKey(x => x.MessageId).OnDelete(DeleteBehavior.Cascade);
            b.Ignore(x => x.HasAddress);
            b.UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<CustomRecipientList>(b =>
        {
            b.ToTable("custom_recipient_lists");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.Name).HasMaxLength(120).IsRequired();
            b.Property(x => x.CreatedByUserId).IsRequired();
            b.Property(x => x.CreatedAt).IsRequired();
            b.Property(x => x.UpdatedAt).IsRequired();
            b.Ignore(x => x.Members);
            b.Ignore(x => x.PupilIds);
            b.Ignore(x => x.DomainEvents);
            b.UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<CustomRecipientMember>(b =>
        {
            b.ToTable("custom_recipient_members");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.ListId).IsRequired();
            b.Property(x => x.PupilId).IsRequired();
            b.HasIndex(x => new { x.ListId, x.PupilId }).IsUnique();
            b.HasOne<CustomRecipientList>().WithMany().HasForeignKey(x => x.ListId).OnDelete(DeleteBehavior.Cascade);
            b.UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<SchoolEvent>(b =>
        {
            b.ToTable("school_events");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.Title).HasMaxLength(200).IsRequired();
            b.Property(x => x.EventType).HasMaxLength(32).IsRequired();
            b.Property(x => x.StartsAt).IsRequired();
            b.Property(x => x.EndsAt).IsRequired();
            b.Property(x => x.Location).HasMaxLength(200).IsRequired();
            b.Property(x => x.Status).HasMaxLength(16).IsRequired();
            b.Property(x => x.CreatedByUserId).IsRequired();
            b.Property(x => x.CreatedAt).IsRequired();
            b.Property(x => x.UpdatedAt).IsRequired();
            b.HasIndex(x => x.StartsAt);
            b.Ignore(x => x.Assignments);
            b.Ignore(x => x.DomainEvents);
            b.UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<EventAssignment>(b =>
        {
            b.ToTable("event_assignments");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.EventId).IsRequired();
            b.Property(x => x.PupilId).IsRequired();
            b.Property(x => x.ConsentStatus).HasMaxLength(16).IsRequired();
            b.Property(x => x.AttendanceStatus).HasMaxLength(16).IsRequired();
            b.Property(x => x.AssignedAt).IsRequired();
            b.HasIndex(x => new { x.EventId, x.PupilId }).IsUnique();
            b.HasOne<SchoolEvent>().WithMany().HasForeignKey(x => x.EventId).OnDelete(DeleteBehavior.Cascade);
            b.UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<ImprovementPriority>(b =>
        {
            b.ToTable("improvement_priorities");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.Title).HasMaxLength(200).IsRequired();
            b.Property(x => x.Description).HasMaxLength(2000).IsRequired();
            b.Property(x => x.AcademicYear).HasMaxLength(16).IsRequired();
            b.Property(x => x.Status).HasMaxLength(16).IsRequired();
            b.Property(x => x.CreatedByUserId).IsRequired();
            b.Property(x => x.CreatedAt).IsRequired();
            b.Property(x => x.UpdatedAt).IsRequired();
            b.HasIndex(x => x.AcademicYear);
            b.Ignore(x => x.DomainEvents);
            b.UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<LessonObservation>(b =>
        {
            b.ToTable("lesson_observations");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.TeacherStaffId).IsRequired();
            b.Property(x => x.ObserverUserId).IsRequired();
            b.Property(x => x.ImprovementPriorityId).IsRequired();
            b.Property(x => x.ObservedAt).IsRequired();
            b.Property(x => x.Subject).HasMaxLength(64).IsRequired();
            b.Property(x => x.YearGroup).HasMaxLength(16).IsRequired();
            b.Property(x => x.Judgement).HasMaxLength(32).IsRequired();
            b.Property(x => x.Notes).HasMaxLength(4000).IsRequired();
            b.Property(x => x.RecordedAt).IsRequired();
            b.HasIndex(x => x.ImprovementPriorityId);
            b.HasOne<ImprovementPriority>().WithMany().HasForeignKey(x => x.ImprovementPriorityId).OnDelete(DeleteBehavior.Restrict);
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
