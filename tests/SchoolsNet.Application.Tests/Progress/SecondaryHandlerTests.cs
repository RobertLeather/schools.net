using Moq;
using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Analytics;
using SchoolsNet.Application.Common;
using SchoolsNet.Application.Exams;
using SchoolsNet.Application.Progress;
using SchoolsNet.Domain.Analytics;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.Exams;
using SchoolsNet.Domain.Identity;
using SchoolsNet.Domain.Modules;
using SchoolsNet.Domain.People;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Progress;

namespace SchoolsNet.Application.Tests.Progress;

public sealed class SecondaryHandlerTests
{
    [Fact]
    public async Task Progress_is_isolated_to_the_school_database()
    {
        var oak = SeedOak();
        var river = SeedRiver();
        var teacher = User(RoleNames.Teacher);

        var oakBoard = await ProgressHandler(oak, teacher).HandleAsync(
            new GetProgressBoardQuery("2026/2027", "autumn", null, ProgressSubjects.English));
        Assert.True(oakBoard.Succeeded);
        Assert.Empty(oakBoard.Value!.Rows);

        var riverBoard = await ProgressHandler(river, teacher).HandleAsync(
            new GetProgressBoardQuery("2026/2027", "autumn", null, ProgressSubjects.English));
        Assert.True(riverBoard.Succeeded);
        Assert.Contains(riverBoard.Value!.Rows, r => r.FamilyName == "Rivers");
        Assert.DoesNotContain(riverBoard.Value.Rows, r => r.FamilyName == "Oakley");
    }

    [Fact]
    public async Task Parent_cannot_view_progress_and_sbm_cannot_record_it()
    {
        var river = SeedRiver();
        var parent = await ProgressHandler(river, User(RoleNames.Parent)).HandleAsync(
            new GetProgressBoardQuery("2026/2027", "autumn", null, null));
        Assert.Equal(AppErrorCodes.Forbidden, parent.ErrorCode);

        var pupil = river.Pupils.Items[0];
        var sbm = await new RecordProgressHandler(
            ResolvedTenant(), User(RoleNames.SchoolBusinessManager), EnabledModules(), river.Pupils, river.Progress, Audit())
            .HandleAsync(new RecordProgressCommand(
                pupil.Id, ProgressSubjects.Science, "2026/2027", "autumn", "5", "5", ProgressEfforts.Good));
        Assert.Equal(AppErrorCodes.Forbidden, sbm.ErrorCode);

        var teacher = await new RecordProgressHandler(
            ResolvedTenant(), User(RoleNames.Teacher), EnabledModules(), river.Pupils, river.Progress, Audit())
            .HandleAsync(new RecordProgressCommand(
                pupil.Id, ProgressSubjects.Science, "2026/2027", "autumn", "5", "5", ProgressEfforts.Good));
        Assert.True(teacher.Succeeded);
        Assert.Equal(ProgressStatuses.OnTrack, teacher.Value!.Status);
    }

    [Fact]
    public async Task Primary_pupil_is_rejected_and_disabled_module_is_forbidden()
    {
        var oak = SeedOak();
        var pupil = oak.Pupils.Items[0];
        var rejected = await new RecordProgressHandler(
            ResolvedTenant(), User(RoleNames.Teacher), EnabledModules(), oak.Pupils, oak.Progress, Audit())
            .HandleAsync(new RecordProgressCommand(
                pupil.Id, ProgressSubjects.English, "2026/2027", "autumn", "4", "4", ProgressEfforts.Good));
        Assert.Equal(AppErrorCodes.ValidationFailed, rejected.ErrorCode);

        var disabled = await new GetAnalyticsHandler(
            ResolvedTenant(), User(RoleNames.Teacher), Disabled(ModuleRegistration.PassAnalytics),
            oak.Pupils, oak.Progress, oak.Interventions)
            .HandleAsync(new GetAnalyticsQuery("2026/2027", "autumn"));
        Assert.Equal(AppErrorCodes.Forbidden, disabled.ErrorCode);
    }

    [Fact]
    public async Task Slt_opens_intervention_and_records_sef_teacher_cannot()
    {
        var river = SeedRiver();
        var pupil = river.Pupils.Items.Single(p => p.Name.FamilyName == "Riverton");
        var teacher = await new OpenInterventionHandler(
            ResolvedTenant(), User(RoleNames.Teacher), EnabledModules(), river.Pupils, river.Interventions, Audit())
            .HandleAsync(new OpenInterventionCommand(pupil.Id, ProgressSubjects.Science, "2026/2027", "Below target.", "Science clinic."));
        Assert.Equal(AppErrorCodes.Forbidden, teacher.ErrorCode);

        var slt = await new OpenInterventionHandler(
            ResolvedTenant(), User(RoleNames.Slt), EnabledModules(), river.Pupils, river.Interventions, Audit())
            .HandleAsync(new OpenInterventionCommand(pupil.Id, ProgressSubjects.Science, "2026/2027", "Below target.", "Science clinic."));
        Assert.True(slt.Succeeded);

        var analytics = await new GetAnalyticsHandler(
            ResolvedTenant(), User(RoleNames.Slt), EnabledModules(), river.Pupils, river.Progress, river.Interventions)
            .HandleAsync(new GetAnalyticsQuery("2026/2027", "autumn"));
        Assert.True(analytics.Succeeded);
        Assert.DoesNotContain(analytics.Value!.Candidates, c => c.PupilId == pupil.Id && c.Subject == ProgressSubjects.Science);
        Assert.Contains(analytics.Value.SefLines, l => l.Judgement == SefJudgements.Strength);

        var evidence = await new RecordSefEvidenceHandler(
            ResolvedTenant(), User(RoleNames.Headteacher), EnabledModules(), river.Evidence, Audit())
            .HandleAsync(new RecordSefEvidenceCommand("2026/2027", "ks4", SefJudgements.Strength, "Maths is on track."));
        Assert.True(evidence.Succeeded);
        Assert.Equal(SefAspects.Progress, evidence.Value!.Aspect);
    }

    [Fact]
    public async Task Exams_are_flagged_and_limited_to_exam_officers()
    {
        var river = SeedRiver();
        var pupil = river.Pupils.Items.Single(p => p.Name.FamilyName == "Rivers");
        var disabled = await new ListExamEntriesHandler(
            ResolvedTenant(), User(RoleNames.SchoolBusinessManager), Disabled(ModuleRegistration.Exams), river.Pupils, river.Exams)
            .HandleAsync(new ListExamEntriesQuery("2027-06"));
        Assert.Equal(AppErrorCodes.Forbidden, disabled.ErrorCode);

        var teacher = await new EnterExamHandler(
            ResolvedTenant(), User(RoleNames.Teacher), EnabledModules(), river.Pupils, river.Exams, Audit())
            .HandleAsync(new EnterExamCommand(pupil.Id, ExamQualifications.Gcse, ProgressSubjects.Science, "2027-06", "1SC0"));
        Assert.Equal(AppErrorCodes.Forbidden, teacher.ErrorCode);

        var sbm = await new EnterExamHandler(
            ResolvedTenant(), User(RoleNames.SchoolBusinessManager), EnabledModules(), river.Pupils, river.Exams, Audit())
            .HandleAsync(new EnterExamCommand(pupil.Id, ExamQualifications.Gcse, ProgressSubjects.Science, "2027-06", "1SC0"));
        Assert.True(sbm.Succeeded);
        Assert.Equal(ExamEntryStatuses.Entered, sbm.Value!.Status);

        var duplicate = await new EnterExamHandler(
            ResolvedTenant(), User(RoleNames.SchoolBusinessManager), EnabledModules(), river.Pupils, river.Exams, Audit())
            .HandleAsync(new EnterExamCommand(pupil.Id, ExamQualifications.Gcse, ProgressSubjects.Science, "summer-2027", "1SC0"));
        Assert.Equal(AppErrorCodes.Conflict, duplicate.ErrorCode);

        var resulted = await new RecordExamResultHandler(
            ResolvedTenant(), User(RoleNames.Headteacher), EnabledModules(), river.Pupils, river.Exams, Audit())
            .HandleAsync(new RecordExamResultCommand(sbm.Value.Id, "6"));
        Assert.True(resulted.Succeeded);
        Assert.Equal("6", resulted.Value!.ResultGrade);

        var listed = await new ListExamEntriesHandler(
            ResolvedTenant(), User(RoleNames.Teacher), EnabledModules(), river.Pupils, river.Exams)
            .HandleAsync(new ListExamEntriesQuery(null));
        Assert.True(listed.Succeeded);
        Assert.Contains(listed.Value!, e => e.FamilyName == "Rivers" && e.Status == ExamEntryStatuses.Resulted);
        Assert.DoesNotContain(listed.Value!, e => e.FamilyName == "Oakley");
    }

    private static GetProgressBoardHandler ProgressHandler(SchoolState school, ICurrentUser user) =>
        new(ResolvedTenant(), user, EnabledModules(), school.Pupils, school.Progress);

    private static SchoolState SeedOak()
    {
        var school = new SchoolState();
        school.Pupils.Items.Add(Pupil.Create(PersonName.Create("Alice", "Oakley"), yearGroup: "Y3"));
        return school;
    }

    private static SchoolState SeedRiver()
    {
        var school = new SchoolState();
        var bob = Pupil.Create(PersonName.Create("Bob", "Rivers"), yearGroup: "Y10");
        var maya = Pupil.Create(PersonName.Create("Maya", "Riverton"), yearGroup: "Y10");
        school.Pupils.Items.Add(bob);
        school.Pupils.Items.Add(maya);
        var user = Guid.CreateVersion7();
        school.Progress.Items.Add(ProgressRecord.Record(
            bob.Id, ProgressSubjects.English, "2026/2027", ProgressCheckpoints.Autumn,
            SecondaryKeyStages.KeyStage4, "Y10", "4", "6", ProgressEfforts.RequiresImprovement, user));
        school.Progress.Items.Add(ProgressRecord.Record(
            maya.Id, ProgressSubjects.English, "2026/2027", ProgressCheckpoints.Autumn,
            SecondaryKeyStages.KeyStage4, "Y10", "5", "5", ProgressEfforts.Good, user));
        school.Progress.Items.Add(ProgressRecord.Record(
            bob.Id, ProgressSubjects.Maths, "2026/2027", ProgressCheckpoints.Autumn,
            SecondaryKeyStages.KeyStage4, "Y10", "7", "6", ProgressEfforts.Good, user));
        school.Progress.Items.Add(ProgressRecord.Record(
            maya.Id, ProgressSubjects.Maths, "2026/2027", ProgressCheckpoints.Autumn,
            SecondaryKeyStages.KeyStage4, "Y10", "6", "6", ProgressEfforts.Excellent, user));
        school.Progress.Items.Add(ProgressRecord.Record(
            maya.Id, ProgressSubjects.Science, "2026/2027", ProgressCheckpoints.Autumn,
            SecondaryKeyStages.KeyStage4, "Y10", "3", "5", ProgressEfforts.RequiresImprovement, user));
        school.Interventions.Items.Add(AnalyticsIntervention.Open(
            bob.Id, ProgressSubjects.English, "2026/2027", SecondaryKeyStages.KeyStage4,
            "Two grades below target.", "Weekly English group.", user));
        return school;
    }

    private static ICurrentTenant ResolvedTenant()
    {
        var tenant = new Mock<ICurrentTenant>();
        tenant.SetupGet(t => t.IsResolved).Returns(true);
        tenant.SetupGet(t => t.TenantId).Returns(Guid.CreateVersion7());
        tenant.SetupGet(t => t.DatabaseName).Returns("school_river");
        tenant.SetupGet(t => t.Slug).Returns("river");
        return tenant.Object;
    }

    private static ICurrentUser User(string role)
    {
        var user = new Mock<ICurrentUser>();
        user.SetupGet(u => u.IsAuthenticated).Returns(true);
        user.SetupGet(u => u.UserId).Returns(Guid.CreateVersion7());
        user.SetupGet(u => u.Email).Returns("staff@river.schools.local");
        user.SetupGet(u => u.Roles).Returns([role]);
        return user.Object;
    }

    private static IModuleRepository EnabledModules()
    {
        var modules = new Mock<IModuleRepository>();
        modules.Setup(m => m.IsEnabledAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
        return modules.Object;
    }

    private static IModuleRepository Disabled(string moduleId)
    {
        var modules = new Mock<IModuleRepository>();
        modules.Setup(m => m.IsEnabledAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string id, CancellationToken _) => !string.Equals(id, moduleId, StringComparison.OrdinalIgnoreCase));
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
        public PupilRepo Pupils { get; } = new();
        public ProgressRepo Progress { get; } = new();
        public InterventionRepo Interventions { get; } = new();
        public EvidenceRepo Evidence { get; } = new();
        public ExamRepo Exams { get; } = new();
    }

    private sealed class PupilRepo : IPupilRepository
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
        public Task AddContactLinkAsync(PupilContactLink link, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<IReadOnlyList<PupilContactLink>> GetContactLinksAsync(Guid pupilId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<PupilContactLink>>([]);
    }

    private sealed class ProgressRepo : IProgressRecordRepository
    {
        public List<ProgressRecord> Items { get; } = [];
        public Task<ProgressRecord?> GetByKeyAsync(Guid pupilId, string subject, string academicYear, string checkpoint, CancellationToken cancellationToken = default)
        {
            var subjectKey = ProgressSubjects.Normalise(subject);
            var point = ProgressCheckpoints.Normalise(checkpoint);
            return Task.FromResult(Items.FirstOrDefault(r =>
                r.PupilId == pupilId && r.Subject == subjectKey && r.AcademicYear == academicYear.Trim() && r.Checkpoint == point));
        }
        public Task<IReadOnlyList<ProgressRecord>> ListAsync(string academicYear, string? checkpoint, IReadOnlyCollection<Guid>? pupilIds, CancellationToken cancellationToken = default)
        {
            IEnumerable<ProgressRecord> query = Items.Where(r => r.AcademicYear == academicYear.Trim());
            if (!string.IsNullOrWhiteSpace(checkpoint))
            {
                var point = ProgressCheckpoints.Normalise(checkpoint);
                query = query.Where(r => r.Checkpoint == point);
            }
            if (pupilIds is { Count: > 0 })
            {
                query = query.Where(r => pupilIds.Contains(r.PupilId));
            }
            return Task.FromResult<IReadOnlyList<ProgressRecord>>(query.ToList());
        }
        public Task AddAsync(ProgressRecord record, CancellationToken cancellationToken = default)
        {
            Items.Add(record);
            return Task.CompletedTask;
        }
        public Task UpdateAsync(ProgressRecord record, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InterventionRepo : IAnalyticsInterventionRepository
    {
        public List<AnalyticsIntervention> Items { get; } = [];
        public Task<AnalyticsIntervention?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.FirstOrDefault(i => i.Id == id));
        public Task<AnalyticsIntervention?> FindOpenAsync(Guid pupilId, string subject, string academicYear, CancellationToken cancellationToken = default)
        {
            var subjectKey = ProgressSubjects.Normalise(subject);
            return Task.FromResult(Items.FirstOrDefault(i =>
                i.PupilId == pupilId && i.Subject == subjectKey && i.AcademicYear == academicYear.Trim() && i.IsOpen));
        }
        public Task<IReadOnlyList<AnalyticsIntervention>> ListAsync(string academicYear, string? status, CancellationToken cancellationToken = default)
        {
            IEnumerable<AnalyticsIntervention> query = Items.Where(i => i.AcademicYear == academicYear.Trim());
            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(i => i.Status == status);
            }
            return Task.FromResult<IReadOnlyList<AnalyticsIntervention>>(query.ToList());
        }
        public Task AddAsync(AnalyticsIntervention intervention, CancellationToken cancellationToken = default)
        {
            Items.Add(intervention);
            return Task.CompletedTask;
        }
        public Task UpdateAsync(AnalyticsIntervention intervention, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class EvidenceRepo : ISefEvidenceRepository
    {
        public List<SefEvidence> Items { get; } = [];
        public Task<IReadOnlyList<SefEvidence>> ListAsync(string academicYear, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<SefEvidence>>(Items.Where(e => e.AcademicYear == academicYear.Trim()).ToList());
        public Task AddAsync(SefEvidence evidence, CancellationToken cancellationToken = default)
        {
            Items.Add(evidence);
            return Task.CompletedTask;
        }
    }

    private sealed class ExamRepo : IExamEntryRepository
    {
        public List<ExamEntry> Items { get; } = [];
        public Task<ExamEntry?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.FirstOrDefault(e => e.Id == id));
        public Task<ExamEntry?> GetByKeyAsync(Guid pupilId, string qualification, string subject, string series, CancellationToken cancellationToken = default)
        {
            var qualificationKey = ExamQualifications.Normalise(qualification);
            var subjectKey = ProgressSubjects.Normalise(subject);
            var seriesKey = ExamSeries.Normalise(series);
            return Task.FromResult(Items.FirstOrDefault(e =>
                e.PupilId == pupilId && e.Qualification == qualificationKey && e.Subject == subjectKey && e.Series == seriesKey));
        }
        public Task<IReadOnlyList<ExamEntry>> ListAsync(string? series, CancellationToken cancellationToken = default)
        {
            IEnumerable<ExamEntry> query = Items;
            if (!string.IsNullOrWhiteSpace(series))
            {
                var seriesKey = ExamSeries.Normalise(series);
                query = query.Where(e => e.Series == seriesKey);
            }
            return Task.FromResult<IReadOnlyList<ExamEntry>>(query.ToList());
        }
        public Task AddAsync(ExamEntry entry, CancellationToken cancellationToken = default)
        {
            Items.Add(entry);
            return Task.CompletedTask;
        }
        public Task UpdateAsync(ExamEntry entry, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
