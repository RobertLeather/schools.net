using Moq;
using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Application.Records;
using SchoolsNet.Application.Tracker;
using SchoolsNet.Domain.Assessments;
using SchoolsNet.Domain.Attendance;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.Behaviour;
using SchoolsNet.Domain.Identity;
using SchoolsNet.Domain.Meals;
using SchoolsNet.Domain.Organisation;
using SchoolsNet.Domain.People;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Reporting;
using SchoolsNet.Domain.Statutory;
using SchoolsNet.Domain.Tracker;

namespace SchoolsNet.Application.Tests.Tracker;

public sealed class TrackerHandlerTests
{
    [Fact]
    public async Task Teacher_sees_oak_gaps_and_cannot_see_river_pupils()
    {
        var oak = SeedOak();
        var river = SeedRiver();
        var teacher = User(RoleNames.Teacher);

        var oakGrid = await ClassHandler(oak, teacher).HandleAsync(new GetTrackerClassQuery(null, "2026/2027", "autumn"));
        Assert.True(oakGrid.Succeeded);
        Assert.Contains(oakGrid.Value!.Rows, r => r.FamilyName == "Oakley");
        Assert.DoesNotContain(oakGrid.Value.Rows, r => r.FamilyName == "Rivers");
        Assert.True(oakGrid.Value.GapPupilCount >= 1);

        var riverGrid = await ClassHandler(river, teacher).HandleAsync(new GetTrackerClassQuery(null, "2026/2027", "autumn"));
        Assert.True(riverGrid.Succeeded);
        Assert.Empty(riverGrid.Value!.Rows);
        Assert.DoesNotContain(riverGrid.Value.Rows, r => r.FamilyName == "Oakley");
    }

    [Fact]
    public async Task Ingest_creates_statutory_judgements_without_rekey()
    {
        var oak = SeedOak();
        var handler = new IngestMisAssessmentsHandler(
            ResolvedTenant(), User(RoleNames.Teacher), EnabledModules(), oak.Results, oak.Judgements, Audit());

        var result = await handler.HandleAsync(new IngestMisAssessmentsCommand("2026/2027"));
        Assert.True(result.Succeeded);
        Assert.True(result.Value!.Inserted >= 1);
        Assert.Contains(oak.Judgements.Items, j => j.Source == TrackerSources.Statutory && j.Subject == TrackerSubjects.Phonics);
    }

    [Fact]
    public async Task Parent_cannot_view_tracker()
    {
        var oak = SeedOak();
        var result = await ClassHandler(oak, User(RoleNames.Parent))
            .HandleAsync(new GetTrackerClassQuery(null, "2026/2027", "autumn"));
        Assert.False(result.Succeeded);
        Assert.Equal(AppErrorCodes.Forbidden, result.ErrorCode);
    }

    [Fact]
    public async Task Sbm_cannot_update_formative_but_teacher_can()
    {
        var oak = SeedOak();
        var pupil = oak.Pupils.Items[0];
        var sbm = await new RecordFormativeJudgementHandler(
            ResolvedTenant(), User(RoleNames.SchoolBusinessManager), EnabledModules(), oak.Pupils, oak.Judgements, Audit())
            .HandleAsync(new RecordFormativeJudgementCommand(
                pupil.Id, TrackerSubjects.Reading, "2026/2027", "autumn", TrackerOutcomes.Expected));
        Assert.False(sbm.Succeeded);
        Assert.Equal(AppErrorCodes.Forbidden, sbm.ErrorCode);

        var teacher = await new RecordFormativeJudgementHandler(
            ResolvedTenant(), User(RoleNames.Teacher), EnabledModules(), oak.Pupils, oak.Judgements, Audit())
            .HandleAsync(new RecordFormativeJudgementCommand(
                pupil.Id, TrackerSubjects.Writing, "2026/2027", "autumn", TrackerOutcomes.GreaterDepth));
        Assert.True(teacher.Succeeded);
        Assert.Equal(TrackerSources.Formative, teacher.Value!.Source);
    }

    [Fact]
    public async Task Role_home_uses_teacher_sbm_slt_and_mat_views()
    {
        var oak = SeedOak();
        var teacher = await HomeHandler(oak, User(RoleNames.Teacher), ResolvedTenant())
            .HandleAsync(new GetRoleHomeQuery());
        Assert.True(teacher.Succeeded);
        Assert.Equal(RoleViews.Teacher, teacher.Value!.RoleView);
        Assert.Contains(teacher.Value.Links, l => l.Href == "/app/tracker");

        var sbm = await HomeHandler(oak, User(RoleNames.SchoolBusinessManager), ResolvedTenant())
            .HandleAsync(new GetRoleHomeQuery());
        Assert.True(sbm.Succeeded);
        Assert.Equal(RoleViews.Sbm, sbm.Value!.RoleView);
        Assert.Contains(sbm.Value.Links, l => l.Href == "/app/returns");

        var slt = await HomeHandler(oak, User(RoleNames.Headteacher), ResolvedTenant())
            .HandleAsync(new GetRoleHomeQuery());
        Assert.True(slt.Succeeded);
        Assert.Equal(RoleViews.Slt, slt.Value!.RoleView);

        var matId = Guid.CreateVersion7();
        oak.MatTracker.Snapshots =
        [
            new SchoolTrackerSnapshot(matId, "oak", "Oak Primary", 3, 1, 4)
        ];
        oak.MatSchools.Snapshots =
        [
            new SchoolAggregateSnapshot(matId, "oak", "Oak Primary", 9, 0.96m, 0, 1, 1, 0)
        ];
        var mat = await HomeHandler(oak, User(RoleNames.MatLeader), ResolvedTenant(matId))
            .HandleAsync(new GetRoleHomeQuery());
        Assert.True(mat.Succeeded);
        Assert.Equal(RoleViews.Mat, mat.Value!.RoleView);
        Assert.Single(mat.Value.TrustSchools);
        Assert.Equal("oak", mat.Value.TrustSchools[0].Slug);
        Assert.Equal(3, mat.Value.TrustSchools[0].PupilCount);
        Assert.Equal(1, mat.Value.TrustSchools[0].GapPupilCount);
        Assert.DoesNotContain("Oakley", mat.Value.TrustSchools[0].Name);
    }

    private static GetTrackerClassHandler ClassHandler(SchoolState school, ICurrentUser user) =>
        new(ResolvedTenant(), user, EnabledModules(), school.Groups, school.Pupils, school.Judgements, school.Results);

    private static GetRoleHomeHandler HomeHandler(SchoolState school, ICurrentUser user, ICurrentTenant tenant) =>
        new(
            tenant,
            user,
            school.Pupils,
            school.Groups,
            school.Registers,
            school.Codes,
            school.Incidents,
            school.Census,
            school.Eligibility,
            school.Judgements,
            school.Results,
            school.MatSchools,
            school.MatTracker);

    private static SchoolState SeedOak()
    {
        var school = new SchoolState();
        var alice = Pupil.Create(PersonName.Create("Alice", "Oakley"), yearGroup: "Y3", registrationGroup: "3A");
        var nina = Pupil.Create(PersonName.Create("Nina", "Oaklow"), yearGroup: "Y3", registrationGroup: "3A");
        school.Pupils.Items.Add(alice);
        school.Pupils.Items.Add(nina);
        var group = TeachingGroup.Create("Class 3A", "3A", GroupTypes.Registration, "Y3");
        school.Groups.Items.Add(group);
        school.Groups.Memberships.Add(group.AddMember(alice.Id));
        school.Groups.Memberships.Add(group.AddMember(nina.Id));
        var user = Guid.CreateVersion7();
        school.Judgements.Items.Add(TrackerJudgement.Record(
            alice.Id, TrackerSubjects.Writing, "2026/2027", TrackerTerms.Autumn,
            TrackerOutcomes.WorkingTowards, TrackerSources.Formative, user));
        school.Results.Items.Add(StatutoryAssessmentResult.Record(
            nina.Id, StatutoryAssessmentTypes.Phonics, "phonics", "2026/2027", "Wt",
            new DateOnly(2026, 6, 15), user));
        return school;
    }

    private static SchoolState SeedRiver()
    {
        var school = new SchoolState();
        school.Pupils.Items.Add(Pupil.Create(PersonName.Create("Bob", "Rivers"), yearGroup: "Y10", registrationGroup: "10B"));
        return school;
    }

    private static ICurrentTenant ResolvedTenant(Guid? matId = null)
    {
        var tenant = new Mock<ICurrentTenant>();
        tenant.SetupGet(t => t.IsResolved).Returns(true);
        tenant.SetupGet(t => t.TenantId).Returns(Guid.CreateVersion7());
        tenant.SetupGet(t => t.DatabaseName).Returns("school_oak");
        tenant.SetupGet(t => t.Slug).Returns("oak");
        tenant.SetupGet(t => t.MatId).Returns(matId);
        return tenant.Object;
    }

    private static ICurrentUser User(string role)
    {
        var user = new Mock<ICurrentUser>();
        user.SetupGet(u => u.IsAuthenticated).Returns(true);
        user.SetupGet(u => u.UserId).Returns(Guid.CreateVersion7());
        user.SetupGet(u => u.Email).Returns("staff@oak.schools.local");
        user.SetupGet(u => u.Roles).Returns([role]);
        return user.Object;
    }

    private static IModuleRepository EnabledModules()
    {
        var modules = new Mock<IModuleRepository>();
        modules.Setup(m => m.IsEnabledAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
        return modules.Object;
    }

    private static IAuditWriter Audit()
    {
        var audit = new Mock<IAuditWriter>();
        audit.Setup(a => a.WriteAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        return audit.Object;
    }

    private sealed class SchoolState
    {
        public InMemoryPupilRepository Pupils { get; } = new();
        public InMemoryGroupRepository Groups { get; } = new();
        public InMemoryJudgementRepository Judgements { get; } = new();
        public InMemoryResultRepository Results { get; } = new();
        public InMemoryRegisterRepository Registers { get; } = new();
        public InMemoryCodeRepository Codes { get; } = new();
        public InMemoryIncidentRepository Incidents { get; } = new();
        public InMemoryCensusRepository Census { get; } = new();
        public InMemoryEligibilityRepository Eligibility { get; } = new();
        public FakeMatSchools MatSchools { get; } = new();
        public FakeMatTracker MatTracker { get; } = new();
    }

    private sealed class FakeMatSchools : IMatSchoolSnapshotReader
    {
        public IReadOnlyList<SchoolAggregateSnapshot> Snapshots { get; set; } = [];

        public Task<IReadOnlyList<SchoolAggregateSnapshot>> ReadAsync(
            Guid matId, DateOnly from, DateOnly to, CancellationToken cancellationToken = default) =>
            Task.FromResult(Snapshots);
    }

    private sealed class FakeMatTracker : IMatTrackerSnapshotReader
    {
        public IReadOnlyList<SchoolTrackerSnapshot> Snapshots { get; set; } = [];

        public Task<IReadOnlyList<SchoolTrackerSnapshot>> ReadAsync(
            Guid matId, string academicYear, string term, CancellationToken cancellationToken = default) =>
            Task.FromResult(Snapshots);
    }

    private sealed class InMemoryJudgementRepository : ITrackerJudgementRepository
    {
        public List<TrackerJudgement> Items { get; } = [];

        public Task<TrackerJudgement?> GetByKeyAsync(
            Guid pupilId, string subject, string academicYear, string term, CancellationToken cancellationToken = default)
        {
            var subjectKey = TrackerSubjects.Normalise(subject);
            var termKey = TrackerTerms.Normalise(term);
            return Task.FromResult(Items.FirstOrDefault(j =>
                j.PupilId == pupilId
                && j.Subject == subjectKey
                && j.AcademicYear == academicYear
                && j.Term == termKey));
        }

        public Task<IReadOnlyList<TrackerJudgement>> ListAsync(
            string academicYear, string? term, IReadOnlyCollection<Guid>? pupilIds, CancellationToken cancellationToken = default)
        {
            IEnumerable<TrackerJudgement> query = Items.Where(j => j.AcademicYear == academicYear);
            if (!string.IsNullOrWhiteSpace(term))
            {
                query = query.Where(j => j.Term == TrackerTerms.Normalise(term));
            }

            if (pupilIds is { Count: > 0 })
            {
                query = query.Where(j => pupilIds.Contains(j.PupilId));
            }

            return Task.FromResult<IReadOnlyList<TrackerJudgement>>(query.ToList());
        }

        public Task AddAsync(TrackerJudgement judgement, CancellationToken cancellationToken = default)
        {
            Items.Add(judgement);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(TrackerJudgement judgement, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    private sealed class InMemoryResultRepository : IStatutoryAssessmentRepository
    {
        public List<StatutoryAssessmentResult> Items { get; } = [];

        public Task<StatutoryAssessmentResult?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.FirstOrDefault(r => r.Id == id));

        public Task<StatutoryAssessmentResult?> GetByKeyAsync(
            Guid pupilId, string assessmentType, string subject, string academicYear, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.FirstOrDefault(r =>
                r.PupilId == pupilId && r.AssessmentType == assessmentType && r.Subject == subject && r.AcademicYear == academicYear));

        public Task<IReadOnlyList<StatutoryAssessmentResult>> ListAsync(
            Guid? pupilId, string? assessmentType, string? academicYear, CancellationToken cancellationToken = default)
        {
            IEnumerable<StatutoryAssessmentResult> query = Items;
            if (academicYear is not null)
            {
                query = query.Where(r => r.AcademicYear == academicYear);
            }

            return Task.FromResult<IReadOnlyList<StatutoryAssessmentResult>>(query.ToList());
        }

        public Task<IReadOnlyList<StatutoryAssessmentResult>> ListByIdsAsync(
            IEnumerable<Guid> ids, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<StatutoryAssessmentResult>>(Items.Where(r => ids.Contains(r.Id)).ToList());

        public Task AddAsync(StatutoryAssessmentResult result, CancellationToken cancellationToken = default)
        {
            Items.Add(result);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(StatutoryAssessmentResult result, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    private sealed class InMemoryPupilRepository : IPupilRepository
    {
        public List<Pupil> Items { get; } = [];

        public Task<Pupil?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.FirstOrDefault(p => p.Id == id));

        public Task<Pupil?> GetByUpnAsync(string upn, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.FirstOrDefault(p => p.Upn == upn));

        public Task<IReadOnlyList<Pupil>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Pupil>>(Items);

        public Task<IReadOnlyList<Pupil>> ListByIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default)
        {
            var set = ids.ToHashSet();
            return Task.FromResult<IReadOnlyList<Pupil>>(Items.Where(p => set.Contains(p.Id)).ToList());
        }

        public Task AddAsync(Pupil pupil, CancellationToken cancellationToken = default)
        {
            Items.Add(pupil);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(Pupil pupil, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task AddContactLinkAsync(PupilContactLink link, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task<IReadOnlyList<PupilContactLink>> GetContactLinksAsync(
            Guid pupilId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<PupilContactLink>>([]);
    }

    private sealed class InMemoryGroupRepository : ITeachingGroupRepository
    {
        public List<TeachingGroup> Items { get; } = [];
        public List<GroupMembership> Memberships { get; } = [];

        public Task<TeachingGroup?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.FirstOrDefault(g => g.Id == id));

        public Task<IReadOnlyList<TeachingGroup>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<TeachingGroup>>(Items);

        public Task AddAsync(TeachingGroup group, CancellationToken cancellationToken = default)
        {
            Items.Add(group);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(TeachingGroup group, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task AddMembershipAsync(GroupMembership membership, CancellationToken cancellationToken = default)
        {
            Memberships.Add(membership);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<GroupMembership>> ListMembershipsAsync(
            Guid teachingGroupId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<GroupMembership>>(Memberships.Where(m => m.TeachingGroupId == teachingGroupId).ToList());

        public Task<IReadOnlyList<GroupMembership>> ListMembershipsForPupilAsync(
            Guid pupilId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<GroupMembership>>(Memberships.Where(m => m.PupilId == pupilId).ToList());
    }

    private sealed class InMemoryRegisterRepository : IAttendanceRegisterRepository
    {
        public Task<AttendanceRegister?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult<AttendanceRegister?>(null);

        public Task<AttendanceRegister?> GetByGroupSessionAsync(
            Guid teachingGroupId, DateOnly sessionDate, string session, CancellationToken cancellationToken = default) =>
            Task.FromResult<AttendanceRegister?>(null);

        public Task<IReadOnlyList<AttendanceRegister>> ListAsync(
            DateOnly? from, DateOnly? to, Guid? teachingGroupId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<AttendanceRegister>>([]);

        public Task<IReadOnlyList<AttendanceRegister>> ListForPupilsAsync(
            IReadOnlyCollection<Guid> pupilIds, DateOnly from, DateOnly to, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<AttendanceRegister>>([]);

        public Task AddAsync(AttendanceRegister register, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task UpdateAsync(AttendanceRegister register, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    private sealed class InMemoryCodeRepository : IAttendanceCodeRepository
    {
        public Task<IReadOnlyList<AttendanceCode>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<AttendanceCode>>([]);
    }

    private sealed class InMemoryIncidentRepository : IBehaviourIncidentRepository
    {
        public Task<BehaviourIncident?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult<BehaviourIncident?>(null);

        public Task<IReadOnlyList<BehaviourIncident>> ListAsync(
            DateOnly? from, DateOnly? to, string? category, string? status, Guid? pupilId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<BehaviourIncident>>([]);

        public Task AddAsync(BehaviourIncident incident, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task UpdateAsync(BehaviourIncident incident, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemoryCensusRepository : ICensusReturnRepository
    {
        public Task<CensusReturn?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult<CensusReturn?>(null);

        public Task<IReadOnlyList<CensusReturn>> ListAsync(string? returnType, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<CensusReturn>>([]);

        public Task AddAsync(CensusReturn censusReturn, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task UpdateAsync(CensusReturn censusReturn, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemoryEligibilityRepository : IPupilMealEligibilityRepository
    {
        public Task<PupilMealEligibility?> GetByPupilIdAsync(Guid pupilId, CancellationToken cancellationToken = default) =>
            Task.FromResult<PupilMealEligibility?>(null);

        public Task<IReadOnlyList<PupilMealEligibility>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<PupilMealEligibility>>([]);

        public Task AddAsync(PupilMealEligibility eligibility, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task UpdateAsync(PupilMealEligibility eligibility, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
