using Moq;
using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Application.Reporting;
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

namespace SchoolsNet.Application.Tests.Reporting;

public sealed class ReportHandlerTests
{
    [Fact]
    public async Task Teacher_runs_attendance_on_oak_and_cannot_see_river_pupils()
    {
        var (oak, river) = Seed();
        var from = new DateOnly(2026, 10, 1);
        var to = new DateOnly(2026, 10, 8);
        var oakRun = Handler(oak, User(RoleNames.Teacher), TenantWithMat());
        var riverRun = Handler(river, User(RoleNames.Teacher), TenantWithMat(null));

        var result = await oakRun.HandleAsync(new RunReportQuery(ReportIds.Attendance, from, to));
        Assert.True(result.Succeeded);
        var names = string.Join(' ', result.Value!.Tables.SelectMany(t => t.Rows).SelectMany(r => r));
        Assert.Contains("Oakley", names);
        Assert.DoesNotContain("Rivers", names);

        var cross = await riverRun.HandleAsync(new RunReportQuery(ReportIds.Attendance, from, to));
        Assert.True(cross.Succeeded);
        var riverNames = string.Join(' ', cross.Value!.Tables.SelectMany(t => t.Rows).SelectMany(r => r));
        Assert.Contains("Rivers", riverNames);
        Assert.DoesNotContain("Oakley", riverNames);
        Assert.Single(oak.Runs.Items);
        Assert.Single(river.Runs.Items);
        Assert.DoesNotContain(river.Runs.Items, r => r.Id == oak.Runs.Items[0].Id);
    }

    [Fact]
    public async Task Teacher_cannot_run_slt_or_mat_reports()
    {
        var (oak, _) = Seed();
        var handler = Handler(oak, User(RoleNames.Teacher), TenantWithMat());
        var from = new DateOnly(2026, 10, 1);
        var to = new DateOnly(2026, 10, 8);

        var slt = await handler.HandleAsync(new RunReportQuery(ReportIds.SltSummary, from, to));
        Assert.False(slt.Succeeded);
        Assert.Equal(AppErrorCodes.Forbidden, slt.ErrorCode);

        var mat = await handler.HandleAsync(new RunReportQuery(ReportIds.MatSummary, from, to));
        Assert.False(mat.Succeeded);
        Assert.Equal(AppErrorCodes.Forbidden, mat.ErrorCode);
        Assert.Equal(0, oak.MatReader.Calls);
    }

    [Fact]
    public async Task SenCo_sees_send_flags_teacher_does_not_and_notes_never_appear()
    {
        var (oak, _) = Seed();
        var from = new DateOnly(2026, 10, 1);
        var to = new DateOnly(2026, 10, 8);

        var teacher = await Handler(oak, User(RoleNames.Teacher), TenantWithMat())
            .HandleAsync(new RunReportQuery(ReportIds.Behaviour, from, to));
        Assert.True(teacher.Succeeded);
        var teacherText = Flatten(teacher.Value!);
        Assert.DoesNotContain("EHCP", teacherText);
        Assert.DoesNotContain("secret-note", teacherText);

        var senco = await Handler(oak, User(RoleNames.SenCo), TenantWithMat())
            .HandleAsync(new RunReportQuery(ReportIds.Behaviour, from, to));
        Assert.True(senco.Succeeded);
        Assert.True(senco.Value!.IncludedSensitiveFields);
        var sencoText = Flatten(senco.Value);
        Assert.Contains("EHCP", sencoText);
        Assert.DoesNotContain("secret-note", sencoText);
    }

    [Fact]
    public async Task Mat_leader_reads_only_the_current_mat_and_export_is_csv()
    {
        var (oak, _) = Seed();
        var matId = Guid.CreateVersion7();
        oak.MatReader.Snapshots =
        [
            new SchoolAggregateSnapshot(Guid.CreateVersion7(), "oak", "Oak Primary", 2, 0.95m, 0, 1, 1, 0),
            new SchoolAggregateSnapshot(Guid.CreateVersion7(), "river", "River Secondary", 1, 0.90m, 1, 0, 0, 1)
        ];
        var user = User(RoleNames.MatLeader);
        var handler = Handler(oak, user, TenantWithMat(matId));
        var from = new DateOnly(2026, 10, 1);
        var to = new DateOnly(2026, 10, 8);

        var run = await handler.HandleAsync(new RunReportQuery(ReportIds.MatSummary, from, to));
        Assert.True(run.Succeeded);
        Assert.Equal(matId, oak.MatReader.LastMatId);
        var text = Flatten(run.Value!);
        Assert.Contains("oak", text);
        Assert.Contains("river", text);
        Assert.DoesNotContain("Oakley", text);
        Assert.DoesNotContain("secret-note", text);

        var export = await new ExportReportHandler(handler)
            .HandleAsync(new ExportReportQuery(ReportIds.MatSummary, from, to, "csv"));
        Assert.True(export.Succeeded);
        Assert.Equal("text/csv; charset=utf-8", export.Value!.ContentType);
        Assert.EndsWith(".csv", export.Value.FileName);
        var csv = System.Text.Encoding.UTF8.GetString(export.Value.Content);
        Assert.Contains("Oak Primary", csv);
    }

    [Fact]
    public async Task Catalog_is_role_filtered()
    {
        var (oak, _) = Seed();
        var teacher = await new ListReportsHandler(ResolvedTenant(null), User(RoleNames.Teacher), EnabledModules())
            .HandleAsync(new ListReportsQuery());
        Assert.True(teacher.Succeeded);
        Assert.DoesNotContain(teacher.Value!, r => r.Id == ReportIds.MatSummary);

        var mat = await new ListReportsHandler(ResolvedTenant(Guid.CreateVersion7()), User(RoleNames.MatLeader), EnabledModules())
            .HandleAsync(new ListReportsQuery());
        Assert.Contains(mat.Value!, r => r.Id == ReportIds.MatSummary);
    }

    private static string Flatten(ReportResultDto dto) =>
        string.Join(' ', dto.Tables.SelectMany(t => t.Rows).SelectMany(r => r));

    private static (SchoolState Oak, SchoolState River) Seed()
    {
        var oak = new SchoolState();
        var river = new SchoolState();
        var user = Guid.CreateVersion7();
        var oakGroup = TeachingGroup.Create("3A", "3A", GroupTypes.Registration, "Y3");
        var oakPupil = Pupil.Create(PersonName.Create("Alice", "Oakley"), yearGroup: "Y3", registrationGroup: "3A");
        oakPupil.SetProtectedInformation("EHCP", "secret-note");
        oak.Groups.Items.Add(oakGroup);
        oak.Pupils.Items.Add(oakPupil);
        var oakRegister = AttendanceRegister.Open(oakGroup.Id, new DateOnly(2026, 10, 7), "AM", user);
        oakRegister.HydrateMarks([AttendanceMark.Create(oakRegister.Id, oakPupil.Id, "/", null, user)]);
        oak.Registers.Items.Add(oakRegister);
        oak.Incidents.Items.Add(BehaviourIncident.Log(
            new DateTimeOffset(2026, 10, 7, 10, 0, 0, TimeSpan.Zero),
            "Hall",
            "disruption",
            "internal",
            user,
            [(oakPupil.Id, InvolvementRoles.Subject)]));

        var riverGroup = TeachingGroup.Create("7B", "7B", GroupTypes.Registration, "Y7");
        var riverPupil = Pupil.Create(PersonName.Create("Ben", "Rivers"), yearGroup: "Y7", registrationGroup: "7B");
        river.Groups.Items.Add(riverGroup);
        river.Pupils.Items.Add(riverPupil);
        var riverRegister = AttendanceRegister.Open(riverGroup.Id, new DateOnly(2026, 10, 7), "AM", user);
        riverRegister.HydrateMarks([AttendanceMark.Create(riverRegister.Id, riverPupil.Id, "/", null, user)]);
        river.Registers.Items.Add(riverRegister);

        foreach (var code in AttendanceCode.SeedStatutory())
        {
            oak.Codes.Items.Add(code);
            river.Codes.Items.Add(code);
        }

        return (oak, river);
    }

    private static RunReportHandler Handler(SchoolState school, ICurrentUser user, ICurrentTenant tenant) =>
        new(
            tenant,
            user,
            EnabledModules(),
            school.Registers,
            school.Codes,
            school.Groups,
            school.Pupils,
            school.Incidents,
            school.Meals,
            school.Eligibility,
            school.Census,
            school.MatReader,
            school.Runs,
            Audit());

    private static ICurrentTenant ResolvedTenant(Guid? matId)
    {
        var tenant = new Mock<ICurrentTenant>();
        tenant.SetupGet(t => t.IsResolved).Returns(true);
        tenant.SetupGet(t => t.TenantId).Returns(Guid.CreateVersion7());
        tenant.SetupGet(t => t.DatabaseName).Returns("school_oak");
        tenant.SetupGet(t => t.Slug).Returns("oak");
        tenant.SetupGet(t => t.MatId).Returns(matId);
        return tenant.Object;
    }

    private static ICurrentTenant TenantWithMat(Guid? matId = null) =>
        ResolvedTenant(matId ?? Guid.CreateVersion7());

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
        public InMemoryRegisterRepository Registers { get; } = new();
        public InMemoryCodeRepository Codes { get; } = new();
        public InMemoryGroupRepository Groups { get; } = new();
        public InMemoryPupilRepository Pupils { get; } = new();
        public InMemoryIncidentRepository Incidents { get; } = new();
        public InMemoryMealRegisterRepository Meals { get; } = new();
        public InMemoryEligibilityRepository Eligibility { get; } = new();
        public InMemoryCensusRepository Census { get; } = new();
        public FakeMatReader MatReader { get; } = new();
        public InMemoryReportRunRepository Runs { get; } = new();
    }

    private sealed class FakeMatReader : IMatSchoolSnapshotReader
    {
        public IReadOnlyList<SchoolAggregateSnapshot> Snapshots { get; set; } = [];
        public Guid? LastMatId { get; private set; }
        public int Calls { get; private set; }

        public Task<IReadOnlyList<SchoolAggregateSnapshot>> ReadAsync(
            Guid matId,
            DateOnly from,
            DateOnly to,
            CancellationToken cancellationToken = default)
        {
            Calls++;
            LastMatId = matId;
            return Task.FromResult(Snapshots);
        }
    }

    private sealed class InMemoryReportRunRepository : IReportRunRepository
    {
        public List<ReportRun> Items { get; } = [];

        public Task AddAsync(ReportRun run, CancellationToken cancellationToken = default)
        {
            Items.Add(run);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<ReportRun>> ListRecentAsync(int take, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<ReportRun>>(Items.OrderByDescending(r => r.RunAt).Take(take).ToList());
    }

    private sealed class InMemoryRegisterRepository : IAttendanceRegisterRepository
    {
        public List<AttendanceRegister> Items { get; } = [];

        public Task<AttendanceRegister?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.FirstOrDefault(r => r.Id == id));

        public Task<AttendanceRegister?> GetByGroupSessionAsync(
            Guid teachingGroupId,
            DateOnly sessionDate,
            string session,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.FirstOrDefault(r =>
                r.TeachingGroupId == teachingGroupId && r.SessionDate == sessionDate && r.Session == session));

        public Task<IReadOnlyList<AttendanceRegister>> ListAsync(
            DateOnly? from,
            DateOnly? to,
            Guid? teachingGroupId,
            CancellationToken cancellationToken = default)
        {
            IEnumerable<AttendanceRegister> query = Items;
            if (from is not null) query = query.Where(r => r.SessionDate >= from);
            if (to is not null) query = query.Where(r => r.SessionDate <= to);
            if (teachingGroupId is not null) query = query.Where(r => r.TeachingGroupId == teachingGroupId);
            return Task.FromResult<IReadOnlyList<AttendanceRegister>>(query.ToList());
        }

        public Task<IReadOnlyList<AttendanceRegister>> ListForPupilsAsync(
            IReadOnlyCollection<Guid> pupilIds,
            DateOnly from,
            DateOnly to,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<AttendanceRegister>>(
                Items.Where(r => r.SessionDate >= from && r.SessionDate <= to && r.Marks.Any(m => pupilIds.Contains(m.PupilId))).ToList());

        public Task AddAsync(AttendanceRegister register, CancellationToken cancellationToken = default)
        {
            Items.Add(register);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(AttendanceRegister register, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    private sealed class InMemoryCodeRepository : IAttendanceCodeRepository
    {
        public List<AttendanceCode> Items { get; } = [];

        public Task<IReadOnlyList<AttendanceCode>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<AttendanceCode>>(Items);
    }

    private sealed class InMemoryGroupRepository : ITeachingGroupRepository
    {
        public List<TeachingGroup> Items { get; } = [];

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

        public Task AddMembershipAsync(GroupMembership membership, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task<IReadOnlyList<GroupMembership>> ListMembershipsAsync(
            Guid teachingGroupId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<GroupMembership>>([]);

        public Task<IReadOnlyList<GroupMembership>> ListMembershipsForPupilAsync(
            Guid pupilId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<GroupMembership>>([]);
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
            Guid pupilId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<PupilContactLink>>([]);
    }

    private sealed class InMemoryIncidentRepository : IBehaviourIncidentRepository
    {
        public List<BehaviourIncident> Items { get; } = [];

        public Task<BehaviourIncident?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.FirstOrDefault(i => i.Id == id));

        public Task<IReadOnlyList<BehaviourIncident>> ListAsync(
            DateOnly? from,
            DateOnly? to,
            string? category,
            string? status,
            Guid? pupilId,
            CancellationToken cancellationToken = default)
        {
            IEnumerable<BehaviourIncident> query = Items;
            if (from is not null)
            {
                var fromDt = from.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
                query = query.Where(i => i.OccurredAt >= fromDt);
            }

            if (to is not null)
            {
                var toDt = to.Value.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);
                query = query.Where(i => i.OccurredAt <= toDt);
            }

            return Task.FromResult<IReadOnlyList<BehaviourIncident>>(query.ToList());
        }

        public Task AddAsync(BehaviourIncident incident, CancellationToken cancellationToken = default)
        {
            Items.Add(incident);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(BehaviourIncident incident, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    private sealed class InMemoryMealRegisterRepository : IMealRegisterRepository
    {
        public Task<MealRegister?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult<MealRegister?>(null);

        public Task<MealRegister?> GetByDateAsync(DateOnly serviceDate, CancellationToken cancellationToken = default) =>
            Task.FromResult<MealRegister?>(null);

        public Task<IReadOnlyList<MealRegister>> ListAsync(
            DateOnly? from,
            DateOnly? to,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<MealRegister>>([]);

        public Task AddAsync(MealRegister register, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task UpdateAsync(MealRegister register, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemoryEligibilityRepository : IPupilMealEligibilityRepository
    {
        public Task<PupilMealEligibility?> GetByPupilIdAsync(Guid pupilId, CancellationToken cancellationToken = default) =>
            Task.FromResult<PupilMealEligibility?>(null);

        public Task<IReadOnlyList<PupilMealEligibility>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<PupilMealEligibility>>([]);

        public Task AddAsync(PupilMealEligibility eligibility, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task UpdateAsync(PupilMealEligibility eligibility, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    private sealed class InMemoryCensusRepository : ICensusReturnRepository
    {
        public Task<CensusReturn?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult<CensusReturn?>(null);

        public Task<IReadOnlyList<CensusReturn>> ListAsync(string? returnType, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<CensusReturn>>([]);

        public Task AddAsync(CensusReturn censusReturn, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task UpdateAsync(CensusReturn censusReturn, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }
}
