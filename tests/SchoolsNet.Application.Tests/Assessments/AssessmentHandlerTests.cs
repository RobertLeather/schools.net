using Moq;
using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Assessments;
using SchoolsNet.Application.Common;
using SchoolsNet.Domain.Assessments;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.Identity;
using SchoolsNet.Domain.People;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Application.Tests.Assessments;

public sealed class AssessmentHandlerTests
{
    [Fact]
    public async Task Record_once_then_submit_uses_stored_result()
    {
        var school = new SchoolState();
        var pupil = Pupil.Create(PersonName.Create("Alice", "Oakley"), yearGroup: "Y1");
        school.Pupils.Items.Add(pupil);
        var teacher = User(RoleNames.Teacher);
        var recorded = await new RecordStatutoryAssessmentHandler(
            ResolvedTenant(), teacher, EnabledModules(), school.Results, school.Pupils, Audit())
            .HandleAsync(new RecordStatutoryAssessmentCommand(
                pupil.Id, StatutoryAssessmentTypes.Phonics, "phonics", "2026/2027", "Wa", new DateOnly(2026, 6, 15)));
        Assert.True(recorded.Succeeded);

        var again = await new RecordStatutoryAssessmentHandler(
            ResolvedTenant(), teacher, EnabledModules(), school.Results, school.Pupils, Audit())
            .HandleAsync(new RecordStatutoryAssessmentCommand(
                pupil.Id, StatutoryAssessmentTypes.Phonics, "phonics", "2026/2027", "Wt", new DateOnly(2026, 6, 16)));
        Assert.True(again.Succeeded);
        Assert.Equal(recorded.Value!.Id, again.Value!.Id);
        Assert.Equal("Wt", again.Value.Result);
        Assert.Single(school.Results.Items);

        var slt = User(RoleNames.Slt);
        var created = await new CreateAssessmentSubmissionHandler(
            ResolvedTenant(), slt, EnabledModules(), school.Submissions, school.Results, Audit())
            .HandleAsync(new CreateAssessmentSubmissionCommand(
                StatutoryAssessmentTypes.Phonics, "2026/2027", [again.Value.Id]));
        Assert.True(created.Succeeded);
        Assert.Empty(created.Value!.Issues);

        var submitted = await new SubmitAssessmentHandler(
            ResolvedTenant(), slt, EnabledModules(), school.Submissions, school.Results, school.Pupils, EmptyTenants(), Audit())
            .HandleAsync(new SubmitAssessmentCommand(created.Value.Id));
        Assert.True(submitted.Succeeded);
        Assert.Equal("submitted", submitted.Value!.Status);
        Assert.False(string.IsNullOrWhiteSpace(submitted.Value.SubmissionArtefact));
    }

    [Fact]
    public async Task Teacher_cannot_submit_assessment_package()
    {
        var school = new SchoolState();
        var result = await new CreateAssessmentSubmissionHandler(
            ResolvedTenant(), User(RoleNames.Teacher), EnabledModules(), school.Submissions, school.Results, Audit())
            .HandleAsync(new CreateAssessmentSubmissionCommand(
                StatutoryAssessmentTypes.Phonics, "2026/2027", [Guid.CreateVersion7()]));

        Assert.False(result.Succeeded);
        Assert.Equal(AppErrorCodes.Forbidden, result.ErrorCode);
    }

    private static ICurrentTenant ResolvedTenant()
    {
        var tenant = new Mock<ICurrentTenant>();
        tenant.SetupGet(t => t.IsResolved).Returns(true);
        tenant.SetupGet(t => t.TenantId).Returns(Guid.CreateVersion7());
        tenant.SetupGet(t => t.DatabaseName).Returns("school_oak");
        tenant.SetupGet(t => t.Slug).Returns("oak");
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

    private static ITenantRepository EmptyTenants()
    {
        var tenants = new Mock<ITenantRepository>();
        tenants.Setup(t => t.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Domain.Tenancy.Tenant?)null);
        return tenants.Object;
    }

    private sealed class SchoolState
    {
        public InMemoryPupilRepository Pupils { get; } = new();
        public InMemoryResultRepository Results { get; } = new();
        public InMemorySubmissionRepository Submissions { get; } = new();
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

    private sealed class InMemoryResultRepository : IStatutoryAssessmentRepository
    {
        public List<StatutoryAssessmentResult> Items { get; } = [];

        public Task<StatutoryAssessmentResult?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.FirstOrDefault(r => r.Id == id));

        public Task<StatutoryAssessmentResult?> GetByKeyAsync(
            Guid pupilId, string assessmentType, string subject, string academicYear, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.FirstOrDefault(r =>
                r.PupilId == pupilId
                && r.AssessmentType == assessmentType
                && r.Subject == subject
                && r.AcademicYear == academicYear));

        public Task<IReadOnlyList<StatutoryAssessmentResult>> ListAsync(
            Guid? pupilId, string? assessmentType, string? academicYear, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<StatutoryAssessmentResult>>(Items);

        public Task<IReadOnlyList<StatutoryAssessmentResult>> ListByIdsAsync(
            IEnumerable<Guid> ids, CancellationToken cancellationToken = default)
        {
            var set = ids.ToHashSet();
            return Task.FromResult<IReadOnlyList<StatutoryAssessmentResult>>(Items.Where(r => set.Contains(r.Id)).ToList());
        }

        public Task AddAsync(StatutoryAssessmentResult result, CancellationToken cancellationToken = default)
        {
            Items.Add(result);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(StatutoryAssessmentResult result, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    private sealed class InMemorySubmissionRepository : IAssessmentSubmissionRepository
    {
        private readonly Dictionary<Guid, AssessmentSubmission> _items = [];

        public Task<AssessmentSubmission?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_items.GetValueOrDefault(id));

        public Task<IReadOnlyList<AssessmentSubmission>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<AssessmentSubmission>>(_items.Values.ToList());

        public Task AddAsync(AssessmentSubmission submission, CancellationToken cancellationToken = default)
        {
            _items[submission.Id] = submission;
            return Task.CompletedTask;
        }

        public Task UpdateAsync(AssessmentSubmission submission, CancellationToken cancellationToken = default)
        {
            _items[submission.Id] = submission;
            return Task.CompletedTask;
        }
    }
}
