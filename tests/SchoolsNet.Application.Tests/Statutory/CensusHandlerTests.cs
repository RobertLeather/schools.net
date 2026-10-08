using Moq;
using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Application.Statutory;
using SchoolsNet.Domain.Attendance;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.Identity;
using SchoolsNet.Domain.Meals;
using SchoolsNet.Domain.People;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Safeguarding;
using SchoolsNet.Domain.Statutory;

namespace SchoolsNet.Application.Tests.Statutory;

public sealed class CensusHandlerTests
{
    [Fact]
    public async Task Collect_validate_override_and_submit_school_census_from_live_mis()
    {
        var school = new SchoolState();
        var pupil = Pupil.Create(
            PersonName.Create("Alice", "Oakley"),
            dateOfBirth: new DateOnly(2016, 3, 4),
            upn: "A123456789012",
            yearGroup: "Y3",
            registrationGroup: "3A");
        school.Pupils.Items.Add(pupil);
        await school.Eligibility.AddAsync(PupilMealEligibility.Record(
            pupil.Id, MealEligibilityStatuses.Fsm, MealChoices.Hot, Guid.CreateVersion7(), new DateOnly(2026, 1, 1)));
        var user = User(RoleNames.SchoolBusinessManager);
        var created = await new CreateCensusReturnHandler(
            ResolvedTenant(), user, EnabledModules(), school.Returns, Audit())
            .HandleAsync(new CreateCensusReturnCommand(CensusReturnTypes.SchoolCensus, "2026/2027", new DateOnly(2026, 10, 1)));
        Assert.True(created.Succeeded);

        var collected = await new CollectCensusHandler(
            ResolvedTenant(), user, EnabledModules(), school.Returns, school.Pupils, school.Staff,
            school.Eligibility, school.Attendance, school.Codes, school.SendPlans, Audit())
            .HandleAsync(new CollectCensusCommand(created.Value!.Id));
        Assert.True(collected.Succeeded);
        var member = Assert.Single(collected.Value!.Members);
        Assert.Equal("A123456789012", member.Fields["upn"]);
        Assert.Equal(MealEligibilityStatuses.Fsm, member.Fields["fsm_eligibility"]);

        var overridden = await new OverrideCensusFieldHandler(
            ResolvedTenant(), user, EnabledModules(), school.Returns, Audit())
            .HandleAsync(new OverrideCensusFieldCommand(
                created.Value.Id, member.Id, "year_group", "Y4", "Year group correction"));
        Assert.True(overridden.Succeeded);
        Assert.Contains(overridden.Value!.Overrides, o => o.FieldName == "year_group");

        var validated = await new ValidateCensusHandler(
            ResolvedTenant(), user, EnabledModules(), school.Returns, Audit())
            .HandleAsync(new ValidateCensusCommand(created.Value.Id));
        Assert.True(validated.Succeeded);
        Assert.DoesNotContain(validated.Value!.Issues, i => i.Severity == "error");

        var submitted = await new SubmitCensusHandler(
            ResolvedTenant(), user, EnabledModules(), school.Returns, EmptyTenants(), Audit())
            .HandleAsync(new SubmitCensusCommand(created.Value.Id));
        Assert.True(submitted.Succeeded);
        Assert.Equal("submitted", submitted.Value!.Status);
        Assert.Contains("CENSUS", submitted.Value.SubmissionArtefact, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Collect_workforce_from_staff_records()
    {
        var school = new SchoolState();
        school.Staff.Items.Add(StaffMember.Create(
            PersonName.Create("Pat", "Oakstaff"),
            email: "pat@oak.schools.local",
            staffCode: "PO1",
            startDate: new DateOnly(2020, 9, 1)));
        var user = User(RoleNames.Slt);
        var created = await new CreateCensusReturnHandler(
            ResolvedTenant(), user, EnabledModules(), school.Returns, Audit())
            .HandleAsync(new CreateCensusReturnCommand(CensusReturnTypes.SchoolWorkforce, "2026/2027", new DateOnly(2026, 11, 5)));

        var collected = await new CollectCensusHandler(
            ResolvedTenant(), user, EnabledModules(), school.Returns, school.Pupils, school.Staff,
            school.Eligibility, school.Attendance, school.Codes, school.SendPlans, Audit())
            .HandleAsync(new CollectCensusCommand(created.Value!.Id));

        Assert.True(collected.Succeeded);
        var member = Assert.Single(collected.Value!.Members);
        Assert.Equal("PO1", member.Fields["staff_code"]);
    }

    [Fact]
    public async Task Teacher_cannot_work_census()
    {
        var school = new SchoolState();
        var result = await new CreateCensusReturnHandler(
            ResolvedTenant(), User(RoleNames.Teacher), EnabledModules(), school.Returns, Audit())
            .HandleAsync(new CreateCensusReturnCommand(CensusReturnTypes.SchoolCensus, "2026/2027", new DateOnly(2026, 10, 1)));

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
        user.SetupGet(u => u.Email).Returns("sbm@oak.schools.local");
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
        public InMemoryStaffRepository Staff { get; } = new();
        public InMemoryEligibilityRepository Eligibility { get; } = new();
        public InMemoryAttendanceRepository Attendance { get; } = new();
        public InMemoryCodeRepository Codes { get; } = new();
        public InMemorySendPlanRepository SendPlans { get; } = new();
        public InMemoryCensusRepository Returns { get; } = new();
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

    private sealed class InMemoryStaffRepository : IStaffRepository
    {
        public List<StaffMember> Items { get; } = [];

        public Task<StaffMember?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.FirstOrDefault(s => s.Id == id));

        public Task<StaffMember?> GetByUserAccountIdAsync(Guid userAccountId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.FirstOrDefault(s => s.UserAccountId == userAccountId));

        public Task<IReadOnlyList<StaffMember>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<StaffMember>>(Items);

        public Task AddAsync(StaffMember staffMember, CancellationToken cancellationToken = default)
        {
            Items.Add(staffMember);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(StaffMember staffMember, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    private sealed class InMemoryEligibilityRepository : IPupilMealEligibilityRepository
    {
        private readonly List<PupilMealEligibility> _items = [];

        public Task<PupilMealEligibility?> GetByPupilIdAsync(Guid pupilId, CancellationToken cancellationToken = default) =>
            Task.FromResult(_items.FirstOrDefault(e => e.PupilId == pupilId));

        public Task<IReadOnlyList<PupilMealEligibility>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<PupilMealEligibility>>(_items);

        public Task AddAsync(PupilMealEligibility eligibility, CancellationToken cancellationToken = default)
        {
            _items.Add(eligibility);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(PupilMealEligibility eligibility, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    private sealed class InMemoryAttendanceRepository : IAttendanceRegisterRepository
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

    private sealed class InMemorySendPlanRepository : ISendPlanRepository
    {
        public Task<SendPlan?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult<SendPlan?>(null);

        public Task<IReadOnlyList<SendPlan>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<SendPlan>>([]);

        public Task<IReadOnlyList<SendPlan>> ListForPupilAsync(Guid pupilId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<SendPlan>>([]);

        public Task AddAsync(SendPlan plan, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task UpdateAsync(SendPlan plan, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemoryCensusRepository : ICensusReturnRepository
    {
        private readonly Dictionary<Guid, CensusReturn> _items = [];

        public Task<CensusReturn?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_items.GetValueOrDefault(id));

        public Task<IReadOnlyList<CensusReturn>> ListAsync(string? returnType, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<CensusReturn>>(
                _items.Values.Where(r => returnType is null || r.ReturnType == returnType).ToList());

        public Task AddAsync(CensusReturn censusReturn, CancellationToken cancellationToken = default)
        {
            _items[censusReturn.Id] = censusReturn;
            return Task.CompletedTask;
        }

        public Task UpdateAsync(CensusReturn censusReturn, CancellationToken cancellationToken = default)
        {
            _items[censusReturn.Id] = censusReturn;
            return Task.CompletedTask;
        }
    }
}
