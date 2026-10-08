using Moq;
using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Attendance;
using SchoolsNet.Application.Common;
using SchoolsNet.Domain.Attendance;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.Identity;
using SchoolsNet.Domain.Modules;
using SchoolsNet.Domain.Organisation;
using SchoolsNet.Domain.People;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Application.Tests.Attendance;

public sealed class AttendanceHandlerTests
{
    [Fact]
    public async Task Open_and_save_register_is_scoped_to_the_handler_repository()
    {
        var (oak, river, group, pupil) = SeedSchool();
        var oakHandler = new OpenRegisterHandler(
            ResolvedTenant(),
            User(RoleNames.Teacher),
            EnabledModules(),
            oak.Registers,
            oak.Groups,
            oak.Pupils,
            Audit());
        var riverGet = new GetRegisterHandler(
            ResolvedTenant(),
            User(RoleNames.Teacher),
            EnabledModules(),
            river.Registers,
            river.Groups,
            river.Pupils);

        var opened = await oakHandler.HandleAsync(
            new OpenRegisterCommand(group.Id, DateOnly.FromDateTime(DateTime.UtcNow.Date), "AM"));

        Assert.True(opened.Succeeded);
        var cross = await riverGet.HandleAsync(new GetRegisterQuery(opened.Value!.Id));
        Assert.False(cross.Succeeded);
        Assert.Equal(AppErrorCodes.NotFound, cross.ErrorCode);

        var save = new SaveRegisterHandler(
            ResolvedTenant(),
            User(RoleNames.Teacher),
            EnabledModules(),
            oak.Registers,
            oak.Codes,
            oak.Groups,
            oak.Pupils,
            Audit());
        var saved = await save.HandleAsync(
            new SaveRegisterCommand(
                opened.Value.Id,
                [new SaveRegisterMark(pupil.Id, "/", null)]));
        Assert.True(saved.Succeeded);
        Assert.Equal("taken", saved.Value!.Status);
        Assert.Equal("/", Assert.Single(saved.Value.Marks).Code);
    }

    [Fact]
    public async Task Teacher_cannot_amend_historical_register()
    {
        var (school, _, group, pupil) = SeedSchool();
        var user = User(RoleNames.Teacher);
        var opened = AttendanceRegister.Open(group.Id, new DateOnly(2026, 9, 1), "AM", user.UserId!.Value);
        opened.HydrateMarks([AttendanceMark.Create(opened.Id, pupil.Id, "/", null, user.UserId.Value)]);
        await school.Registers.AddAsync(opened);

        var handler = new AmendAttendanceMarkHandler(
            ResolvedTenant(),
            user,
            EnabledModules(),
            school.Registers,
            school.Codes,
            school.Groups,
            school.Pupils,
            Audit());

        var result = await handler.HandleAsync(
            new AmendAttendanceMarkCommand(opened.Id, pupil.Id, "I", "illness"));

        Assert.False(result.Succeeded);
        Assert.Equal(AppErrorCodes.Forbidden, result.ErrorCode);
    }

    [Fact]
    public async Task Slt_can_amend_historical_register_with_audit()
    {
        var (school, _, group, pupil) = SeedSchool();
        var user = User(RoleNames.Slt);
        var opened = AttendanceRegister.Open(group.Id, new DateOnly(2026, 9, 1), "AM", user.UserId!.Value);
        opened.HydrateMarks([AttendanceMark.Create(opened.Id, pupil.Id, "/", null, user.UserId.Value)]);
        await school.Registers.AddAsync(opened);
        var audit = new Mock<IAuditWriter>();
        audit.Setup(a => a.WriteAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var handler = new AmendAttendanceMarkHandler(
            ResolvedTenant(),
            user,
            EnabledModules(),
            school.Registers,
            school.Codes,
            school.Groups,
            school.Pupils,
            audit.Object);

        var result = await handler.HandleAsync(
            new AmendAttendanceMarkCommand(opened.Id, pupil.Id, "I", "illness"));

        Assert.True(result.Succeeded);
        Assert.Equal("I", result.Value!.Marks.Single().Code);
        audit.Verify(
            a => a.WriteAsync(
                It.Is<AuditEvent>(e => e.Action == "attendance.mark_amended"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Disabled_attendance_module_is_forbidden()
    {
        var (school, _, group, _) = SeedSchool();
        var modules = new Mock<IModuleRepository>();
        modules.Setup(m => m.IsEnabledAsync(ModuleRegistration.Attendance, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var handler = new OpenRegisterHandler(
            ResolvedTenant(),
            User(RoleNames.Teacher),
            modules.Object,
            school.Registers,
            school.Groups,
            school.Pupils,
            Audit());

        var result = await handler.HandleAsync(
            new OpenRegisterCommand(group.Id, DateOnly.FromDateTime(DateTime.UtcNow.Date), "AM"));

        Assert.False(result.Succeeded);
        Assert.Equal(AppErrorCodes.Forbidden, result.ErrorCode);
    }

    [Fact]
    public async Task Interventions_flag_persistent_absence()
    {
        var (school, _, group, pupil) = SeedSchool();
        var userId = Guid.CreateVersion7();
        for (var day = 1; day <= 10; day++)
        {
            var date = new DateOnly(2026, 9, day);
            var register = AttendanceRegister.Open(group.Id, date, "AM", userId);
            register.HydrateMarks([
                AttendanceMark.Create(register.Id, pupil.Id, day <= 2 ? "/" : "O", null, userId)
            ]);
            await school.Registers.AddAsync(register);
        }

        var handler = new GetInterventionsHandler(
            ResolvedTenant(),
            User(RoleNames.Teacher),
            EnabledModules(),
            school.Registers,
            school.Codes,
            school.Groups,
            school.Pupils);

        var result = await handler.HandleAsync(
            new GetInterventionsQuery(new DateOnly(2026, 9, 1), new DateOnly(2026, 9, 10), group.Id, null));

        Assert.True(result.Succeeded);
        Assert.Contains(result.Value!, f => f.Flag == "persistent_absence" && f.PupilId == pupil.Id);
    }

    private static (SchoolState Oak, SchoolState River, TeachingGroup Group, Pupil Pupil) SeedSchool()
    {
        var oak = new SchoolState();
        var river = new SchoolState();
        var group = TeachingGroup.Create("3A", "3A", GroupTypes.Registration, "Y3");
        var pupil = Pupil.Create(PersonName.Create("Alice", "Oakley"), yearGroup: "Y3", registrationGroup: "3A");
        oak.Groups.Items.Add(group);
        oak.Groups.Members.Add(group.AddMember(pupil.Id));
        oak.Pupils.Items.Add(pupil);
        foreach (var code in AttendanceCode.SeedStatutory())
        {
            oak.Codes.Items.Add(code);
            river.Codes.Items.Add(code);
        }

        return (oak, river, group, pupil);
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

    private sealed class SchoolState
    {
        public InMemoryGroupRepository Groups { get; } = new();
        public InMemoryPupilRepository Pupils { get; } = new();
        public InMemoryRegisterRepository Registers { get; } = new();
        public InMemoryCodeRepository Codes { get; } = new();
    }

    private sealed class InMemoryGroupRepository : ITeachingGroupRepository
    {
        public List<TeachingGroup> Items { get; } = [];
        public List<GroupMembership> Members { get; } = [];

        public Task<TeachingGroup?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.FirstOrDefault(g => g.Id == id));

        public Task<IReadOnlyList<TeachingGroup>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<TeachingGroup>>(Items);

        public Task AddAsync(TeachingGroup group, CancellationToken cancellationToken = default)
        {
            Items.Add(group);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(TeachingGroup group, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task AddMembershipAsync(GroupMembership membership, CancellationToken cancellationToken = default)
        {
            Members.Add(membership);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<GroupMembership>> ListMembershipsAsync(
            Guid teachingGroupId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<GroupMembership>>(Members.Where(m => m.TeachingGroupId == teachingGroupId).ToList());

        public Task<IReadOnlyList<GroupMembership>> ListMembershipsForPupilAsync(
            Guid pupilId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<GroupMembership>>(Members.Where(m => m.PupilId == pupilId).ToList());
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

    private sealed class InMemoryRegisterRepository : IAttendanceRegisterRepository
    {
        private readonly Dictionary<Guid, AttendanceRegister> _items = [];

        public Task<AttendanceRegister?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_items.GetValueOrDefault(id));

        public Task<AttendanceRegister?> GetByGroupSessionAsync(
            Guid teachingGroupId,
            DateOnly sessionDate,
            string session,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(_items.Values.FirstOrDefault(r =>
                r.TeachingGroupId == teachingGroupId
                && r.SessionDate == sessionDate
                && r.Session == AttendanceSessions.Normalise(session)));

        public Task<IReadOnlyList<AttendanceRegister>> ListAsync(
            DateOnly? from,
            DateOnly? to,
            Guid? teachingGroupId,
            CancellationToken cancellationToken = default)
        {
            IEnumerable<AttendanceRegister> query = _items.Values;
            if (from is not null)
            {
                query = query.Where(r => r.SessionDate >= from);
            }

            if (to is not null)
            {
                query = query.Where(r => r.SessionDate <= to);
            }

            if (teachingGroupId is not null)
            {
                query = query.Where(r => r.TeachingGroupId == teachingGroupId);
            }

            return Task.FromResult<IReadOnlyList<AttendanceRegister>>(query.ToList());
        }

        public Task<IReadOnlyList<AttendanceRegister>> ListForPupilsAsync(
            IReadOnlyCollection<Guid> pupilIds,
            DateOnly from,
            DateOnly to,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<AttendanceRegister>>(
                _items.Values
                    .Where(r => r.SessionDate >= from && r.SessionDate <= to && r.Marks.Any(m => pupilIds.Contains(m.PupilId)))
                    .ToList());

        public Task AddAsync(AttendanceRegister register, CancellationToken cancellationToken = default)
        {
            _items[register.Id] = register;
            return Task.CompletedTask;
        }

        public Task UpdateAsync(AttendanceRegister register, CancellationToken cancellationToken = default)
        {
            _items[register.Id] = register;
            return Task.CompletedTask;
        }
    }

    private sealed class InMemoryCodeRepository : IAttendanceCodeRepository
    {
        public List<AttendanceCode> Items { get; } = [];

        public Task<IReadOnlyList<AttendanceCode>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<AttendanceCode>>(Items);
    }
}
