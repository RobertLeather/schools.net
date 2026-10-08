using Moq;
using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Application.Meals;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.Identity;
using SchoolsNet.Domain.Meals;
using SchoolsNet.Domain.People;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Application.Tests.Meals;

public sealed class MealHandlerTests
{
    [Fact]
    public async Task Open_register_prefills_defaults_and_river_cannot_read_oak()
    {
        var (oak, river, pupil) = Seed();
        var date = new DateOnly(2026, 10, 8);
        await oak.Eligibility.AddAsync(PupilMealEligibility.Record(
            pupil.Id, MealEligibilityStatuses.Fsm, MealChoices.Packed, Guid.CreateVersion7(), date.AddMonths(-1)));

        var opened = await new OpenMealRegisterHandler(
            ResolvedTenant(), User(RoleNames.Teacher), EnabledModules(), oak.Registers, oak.Eligibility, oak.Pupils, Audit())
            .HandleAsync(new OpenMealRegisterCommand(date));

        Assert.True(opened.Succeeded);
        Assert.Equal(MealRegisterStatuses.Open, opened.Value!.Status);
        Assert.Equal(MealChoices.Packed, Assert.Single(opened.Value.Choices).Choice);

        var cross = await new GetMealRegisterHandler(
            ResolvedTenant(), User(RoleNames.Teacher), EnabledModules(), river.Registers, river.Eligibility, river.Pupils)
            .HandleAsync(new GetMealRegisterQuery(opened.Value.Id));
        Assert.False(cross.Succeeded);
        Assert.Equal(AppErrorCodes.NotFound, cross.ErrorCode);
    }

    [Fact]
    public async Task Save_register_marks_exceptions_and_feeds_counts()
    {
        var (school, _, pupil) = Seed();
        var date = new DateOnly(2026, 10, 8);
        var user = User(RoleNames.Teacher);
        await school.Eligibility.AddAsync(PupilMealEligibility.Record(
            pupil.Id, MealEligibilityStatuses.Fsm, MealChoices.Hot, user.UserId!.Value, date.AddMonths(-1)));
        var opened = await new OpenMealRegisterHandler(
            ResolvedTenant(), user, EnabledModules(), school.Registers, school.Eligibility, school.Pupils, Audit())
            .HandleAsync(new OpenMealRegisterCommand(date));

        var saved = await new SaveMealRegisterHandler(
            ResolvedTenant(), user, EnabledModules(), school.Registers, school.Eligibility, school.Pupils, Audit())
            .HandleAsync(new SaveMealRegisterCommand(
                opened.Value!.Id,
                [new SaveMealChoice(pupil.Id, MealChoices.Packed, "kitchen swap")]));

        Assert.True(saved.Succeeded);
        Assert.Equal(MealRegisterStatuses.Taken, saved.Value!.Status);
        Assert.True(Assert.Single(saved.Value.Choices).IsException);

        var report = await new GetMealReportHandler(
            ResolvedTenant(), user, EnabledModules(), school.Registers, school.Eligibility)
            .HandleAsync(new GetMealReportQuery(date, date));
        Assert.True(report.Succeeded);
        Assert.Equal(1, Assert.Single(report.Value!.ByChoice).Count);
        Assert.Equal(MealEligibilityStatuses.Fsm, Assert.Single(report.Value.ByEligibility).Eligibility);
    }

    [Fact]
    public async Task Teacher_cannot_manage_eligibility_sbm_can()
    {
        var (school, _, pupil) = Seed();
        var date = new DateOnly(2026, 10, 8);
        var teacher = await new UpsertMealEligibilityHandler(
            ResolvedTenant(), User(RoleNames.Teacher), EnabledModules(), school.Eligibility, school.Pupils, Audit())
            .HandleAsync(new UpsertMealEligibilityCommand(
                pupil.Id, MealEligibilityStatuses.Fsm, MealChoices.Hot, date, null, "evidence"));
        Assert.False(teacher.Succeeded);
        Assert.Equal(AppErrorCodes.Forbidden, teacher.ErrorCode);

        var sbm = await new UpsertMealEligibilityHandler(
            ResolvedTenant(), User(RoleNames.SchoolBusinessManager), EnabledModules(), school.Eligibility, school.Pupils, Audit())
            .HandleAsync(new UpsertMealEligibilityCommand(
                pupil.Id, MealEligibilityStatuses.Fsm, MealChoices.Hot, date, null, "evidence"));
        Assert.True(sbm.Succeeded);
        Assert.Equal(MealEligibilityStatuses.Fsm, sbm.Value!.Status);
    }

    private static (SchoolState Oak, SchoolState River, Pupil Pupil) Seed()
    {
        var oak = new SchoolState();
        var river = new SchoolState();
        var pupil = Pupil.Create(PersonName.Create("Alice", "Oakley"), yearGroup: "Y3", registrationGroup: "3A");
        oak.Pupils.Items.Add(pupil);
        return (oak, river, pupil);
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

    private sealed class SchoolState
    {
        public InMemoryPupilRepository Pupils { get; } = new();
        public InMemoryEligibilityRepository Eligibility { get; } = new();
        public InMemoryMealRegisterRepository Registers { get; } = new();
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

    private sealed class InMemoryMealRegisterRepository : IMealRegisterRepository
    {
        private readonly Dictionary<Guid, MealRegister> _items = [];

        public Task<MealRegister?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_items.GetValueOrDefault(id));

        public Task<MealRegister?> GetByDateAsync(DateOnly serviceDate, CancellationToken cancellationToken = default) =>
            Task.FromResult(_items.Values.FirstOrDefault(r => r.ServiceDate == serviceDate));

        public Task<IReadOnlyList<MealRegister>> ListAsync(
            DateOnly? from,
            DateOnly? to,
            CancellationToken cancellationToken = default)
        {
            IEnumerable<MealRegister> query = _items.Values;
            if (from is not null)
            {
                query = query.Where(r => r.ServiceDate >= from);
            }

            if (to is not null)
            {
                query = query.Where(r => r.ServiceDate <= to);
            }

            return Task.FromResult<IReadOnlyList<MealRegister>>(query.ToList());
        }

        public Task AddAsync(MealRegister register, CancellationToken cancellationToken = default)
        {
            _items[register.Id] = register;
            return Task.CompletedTask;
        }

        public Task UpdateAsync(MealRegister register, CancellationToken cancellationToken = default)
        {
            _items[register.Id] = register;
            return Task.CompletedTask;
        }
    }
}
