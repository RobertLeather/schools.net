using Moq;
using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Behaviour;
using SchoolsNet.Application.Common;
using SchoolsNet.Application.Safeguarding;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.Behaviour;
using SchoolsNet.Domain.Identity;
using SchoolsNet.Domain.Modules;
using SchoolsNet.Domain.People;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Safeguarding;

namespace SchoolsNet.Application.Tests.Behaviour;

public sealed class BehaviourAndSafeguardingHandlerTests
{
    [Fact]
    public async Task Log_incident_is_not_visible_in_another_school_repository()
    {
        var oakPupils = new InMemoryPupilRepository();
        var riverPupils = new InMemoryPupilRepository();
        var oakIncidents = new InMemoryIncidentRepository();
        var riverIncidents = new InMemoryIncidentRepository();
        var pupil = Pupil.Create(PersonName.Create("Alice", "Oakley"));
        oakPupils.Items.Add(pupil);
        var send = new InMemorySendPlanRepository();

        var oakLog = new LogIncidentHandler(
            ResolvedTenant(),
            User(RoleNames.Teacher),
            EnabledModules(),
            oakIncidents,
            oakPupils,
            send,
            Audit());
        var riverGet = new GetIncidentHandler(
            ResolvedTenant(),
            User(RoleNames.Teacher),
            EnabledModules(),
            riverIncidents,
            riverPupils,
            send);

        var logged = await oakLog.HandleAsync(new LogIncidentCommand(
            DateTimeOffset.UtcNow,
            "Hall",
            "disruption",
            "Talking over the teacher.",
            [new InvolvementInput(pupil.Id, InvolvementRoles.Subject)]));

        Assert.True(logged.Succeeded);
        var cross = await riverGet.HandleAsync(new GetIncidentQuery(logged.Value!.Id));
        Assert.False(cross.Succeeded);
        Assert.Equal(AppErrorCodes.NotFound, cross.ErrorCode);
    }

    [Fact]
    public async Task Teacher_does_not_receive_send_flags_on_incident()
    {
        var pupils = new InMemoryPupilRepository();
        var incidents = new InMemoryIncidentRepository();
        var send = new InMemorySendPlanRepository();
        var pupil = Pupil.Create(PersonName.Create("Alice", "Oakley"));
        pupil.SetProtectedInformation("EHCP", "secret");
        pupils.Items.Add(pupil);

        var handler = new LogIncidentHandler(
            ResolvedTenant(),
            User(RoleNames.Teacher),
            EnabledModules(),
            incidents,
            pupils,
            send,
            Audit());

        var result = await handler.HandleAsync(new LogIncidentCommand(
            DateTimeOffset.UtcNow,
            "Yard",
            "physical",
            "Push in line.",
            [new InvolvementInput(pupil.Id, InvolvementRoles.Subject)]));

        Assert.True(result.Succeeded);
        Assert.Null(result.Value!.SendFlags);
        Assert.Empty(result.Value.SendPlanSummaries);
    }

    [Fact]
    public async Task Teacher_cannot_read_or_write_safeguarding_records()
    {
        var pupils = new InMemoryPupilRepository();
        var pupil = Pupil.Create(PersonName.Create("Alice", "Oakley"));
        pupils.Items.Add(pupil);
        var concerns = new InMemoryConcernRepository();
        var plans = new InMemorySendPlanRepository();
        var teacher = User(RoleNames.Teacher);

        var list = new ListSafeguardingConcernsHandler(ResolvedTenant(), teacher, pupils, concerns);
        var listed = await list.HandleAsync(new ListSafeguardingConcernsQuery(pupil.Id));
        Assert.False(listed.Succeeded);
        Assert.Equal(AppErrorCodes.Forbidden, listed.ErrorCode);

        var create = new CreateSendPlanHandler(ResolvedTenant(), teacher, pupils, plans, Audit());
        var created = await create.HandleAsync(
            new CreateSendPlanCommand(pupil.Id, SendPlanTypes.SenSupport, "Support", null, null));
        Assert.False(created.Succeeded);
        Assert.Equal(AppErrorCodes.Forbidden, created.ErrorCode);
    }

    [Fact]
    public async Task Dsl_can_record_send_plan_and_safeguarding_concern()
    {
        var pupils = new InMemoryPupilRepository();
        var pupil = Pupil.Create(PersonName.Create("Alice", "Oakley"));
        pupils.Items.Add(pupil);
        var plans = new InMemorySendPlanRepository();
        var concerns = new InMemoryConcernRepository();
        var incidents = new InMemoryIncidentRepository();
        var dsl = User(RoleNames.Dsl);

        var planHandler = new CreateSendPlanHandler(ResolvedTenant(), dsl, pupils, plans, Audit());
        var plan = await planHandler.HandleAsync(
            new CreateSendPlanCommand(pupil.Id, SendPlanTypes.Ehcp, "Outcomes", new DateOnly(2026, 12, 1), null));
        Assert.True(plan.Succeeded);
        Assert.Equal(SendPlanTypes.Ehcp, plan.Value!.PlanType);

        var concernHandler = new RecordSafeguardingConcernHandler(
            ResolvedTenant(),
            dsl,
            pupils,
            concerns,
            incidents,
            Audit());
        var concern = await concernHandler.HandleAsync(new RecordSafeguardingConcernCommand(
            pupil.Id,
            DateTimeOffset.UtcNow,
            "attendance_welfare",
            "Follow up unexplained absences.",
            null));
        Assert.True(concern.Succeeded);
        Assert.Equal("attendance_welfare", concern.Value!.Category);
    }

    private static ICurrentTenant ResolvedTenant()
    {
        var tenant = new Mock<ICurrentTenant>();
        tenant.SetupGet(t => t.IsResolved).Returns(true);
        tenant.SetupGet(t => t.TenantId).Returns(Guid.CreateVersion7());
        tenant.SetupGet(t => t.DatabaseName).Returns("school_oak");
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
        modules.Setup(m => m.IsEnabledAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        return modules.Object;
    }

    private static IAuditWriter Audit()
    {
        var audit = new Mock<IAuditWriter>();
        audit.Setup(a => a.WriteAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        return audit.Object;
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

        public Task<IReadOnlyList<Pupil>> ListByIdsAsync(
            IEnumerable<Guid> ids,
            CancellationToken cancellationToken = default)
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
        private readonly Dictionary<Guid, BehaviourIncident> _items = [];

        public Task<BehaviourIncident?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_items.GetValueOrDefault(id));

        public Task<IReadOnlyList<BehaviourIncident>> ListAsync(
            DateOnly? from,
            DateOnly? to,
            string? category,
            string? status,
            Guid? pupilId,
            CancellationToken cancellationToken = default)
        {
            IEnumerable<BehaviourIncident> query = _items.Values;
            if (pupilId is not null)
            {
                query = query.Where(i => i.Involvements.Any(v => v.PupilId == pupilId));
            }

            return Task.FromResult<IReadOnlyList<BehaviourIncident>>(query.ToList());
        }

        public Task AddAsync(BehaviourIncident incident, CancellationToken cancellationToken = default)
        {
            _items[incident.Id] = incident;
            return Task.CompletedTask;
        }

        public Task UpdateAsync(BehaviourIncident incident, CancellationToken cancellationToken = default)
        {
            _items[incident.Id] = incident;
            return Task.CompletedTask;
        }
    }

    private sealed class InMemorySendPlanRepository : ISendPlanRepository
    {
        public List<SendPlan> Items { get; } = [];

        public Task<SendPlan?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.FirstOrDefault(p => p.Id == id));

        public Task<IReadOnlyList<SendPlan>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<SendPlan>>(Items);

        public Task<IReadOnlyList<SendPlan>> ListForPupilAsync(
            Guid pupilId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<SendPlan>>(Items.Where(p => p.PupilId == pupilId).ToList());

        public Task AddAsync(SendPlan plan, CancellationToken cancellationToken = default)
        {
            Items.Add(plan);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(SendPlan plan, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemoryConcernRepository : ISafeguardingConcernRepository
    {
        public List<SafeguardingConcern> Items { get; } = [];

        public Task<SafeguardingConcern?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.FirstOrDefault(c => c.Id == id));

        public Task<IReadOnlyList<SafeguardingConcern>> ListForPupilAsync(
            Guid pupilId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<SafeguardingConcern>>(Items.Where(c => c.PupilId == pupilId).ToList());

        public Task AddAsync(SafeguardingConcern concern, CancellationToken cancellationToken = default)
        {
            Items.Add(concern);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(SafeguardingConcern concern, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }
}
