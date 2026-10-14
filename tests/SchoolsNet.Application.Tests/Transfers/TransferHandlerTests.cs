using Moq;
using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Application.Transfers;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.Identity;
using SchoolsNet.Domain.People;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Safeguarding;
using SchoolsNet.Domain.Transfers;

namespace SchoolsNet.Application.Tests.Transfers;

public sealed class TransferHandlerTests
{
    [Fact]
    public async Task Export_generates_ctf_xml_for_selected_pupils()
    {
        var school = new SchoolState();
        var pupil = Pupil.Create(
            PersonName.Create("Alice", "Oakley"),
            dateOfBirth: new DateOnly(2016, 3, 4),
            upn: "A123456789012",
            yearGroup: "Y3");
        school.Pupils.Items.Add(pupil);

        var exported = await new ExportCtfHandler(
            ResolvedTenant(), User(RoleNames.Headteacher), EnabledModules(), school.Exports, school.Pupils,
            school.Eligibility, school.SendPlans, EmptyTenants(), Audit())
            .HandleAsync(new ExportCtfCommand([pupil.Id], "2026/2027"));

        Assert.True(exported.Succeeded);
        Assert.Contains("CTfile", exported.Value!.Xml, StringComparison.Ordinal);
        Assert.Contains("A123456789012", exported.Value.Xml, StringComparison.Ordinal);
        Assert.Equal(1, exported.Value.PupilCount);
    }

    [Fact]
    public async Task Import_creates_new_pupil_and_records_identity_conflict()
    {
        var school = new SchoolState();
        var existing = Pupil.Create(
            PersonName.Create("Alice", "Oakley"),
            dateOfBirth: new DateOnly(2016, 3, 4),
            upn: "A123456789012");
        school.Pupils.Items.Add(existing);
        var xml = CtfDocument.Generate(
            new CtfSchoolHeader("River Secondary", "100002", "999/4001", "2026/2027"),
            [
                new CtfPupilRecord("A123456789012", "Alicia", "Oakley", new DateOnly(2016, 3, 4), "Y3", "3A", "active", null, null),
                new CtfPupilRecord("B987654321001", "Maya", "Riverton", new DateOnly(2011, 2, 21), "Y10", "10B", "active", null, null)
            ]);

        var imported = await new ImportCtfHandler(
            ResolvedTenant(), User(RoleNames.Headteacher), EnabledModules(), school.Imports, school.Pupils,
            new Mock<ISchoolYearRepository>().Object, Audit())
            .HandleAsync(new ImportCtfCommand("inbound.xml", xml));

        Assert.True(imported.Succeeded);
        Assert.Equal(1, imported.Value!.CreatedCount);
        Assert.Single(imported.Value.Conflicts);
        Assert.Equal(2, school.Pupils.Items.Count);

        var resolved = await new ResolveCtfConflictHandler(
            ResolvedTenant(), User(RoleNames.Headteacher), EnabledModules(), school.Imports, school.Pupils, Audit())
            .HandleAsync(new ResolveCtfConflictCommand(
                imported.Value.Id, imported.Value.Conflicts[0].Id, CtfConflictResolutions.Overwrite));
        Assert.True(resolved.Succeeded);
        Assert.Equal(CtfConflictResolutions.Overwrite, Assert.Single(resolved.Value!.Conflicts).Resolution);
        Assert.Equal("Alicia", existing.Name.GivenName);
    }

    [Fact]
    public async Task Send_s2s_fails_when_endpoint_is_not_configured()
    {
        var school = new SchoolState();
        var export = CtfExport.Create([Guid.CreateVersion7()], "<CTfile />", Guid.CreateVersion7());
        await school.Exports.AddAsync(export);
        var client = new Mock<IS2SClient>();
        client.SetupGet(c => c.IsConfigured).Returns(false);

        var sent = await new SendS2SHandler(
            ResolvedTenant(), User(RoleNames.Headteacher), EnabledModules(), school.Exports, school.S2S, client.Object, Audit())
            .HandleAsync(new SendS2SCommand(export.Id));

        Assert.False(sent.Succeeded);
        Assert.Equal(AppErrorCodes.ValidationFailed, sent.ErrorCode);
        Assert.Contains("S2S", sent.ErrorMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Teacher_cannot_export_ctf()
    {
        var school = new SchoolState();
        var result = await new ExportCtfHandler(
            ResolvedTenant(), User(RoleNames.Teacher), EnabledModules(), school.Exports, school.Pupils,
            school.Eligibility, school.SendPlans, EmptyTenants(), Audit())
            .HandleAsync(new ExportCtfCommand([Guid.CreateVersion7()], "2026/2027"));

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
        user.SetupGet(u => u.Email).Returns("head@oak.schools.local");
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
        public InMemoryEligibilityRepository Eligibility { get; } = new();
        public InMemorySendPlanRepository SendPlans { get; } = new();
        public InMemoryExportRepository Exports { get; } = new();
        public InMemoryImportRepository Imports { get; } = new();
        public InMemoryS2SRepository S2S { get; } = new();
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
        public Task<Domain.Meals.PupilMealEligibility?> GetByPupilIdAsync(
            Guid pupilId, CancellationToken cancellationToken = default) =>
            Task.FromResult<Domain.Meals.PupilMealEligibility?>(null);

        public Task<IReadOnlyList<Domain.Meals.PupilMealEligibility>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Domain.Meals.PupilMealEligibility>>([]);

        public Task AddAsync(Domain.Meals.PupilMealEligibility eligibility, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task UpdateAsync(Domain.Meals.PupilMealEligibility eligibility, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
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

    private sealed class InMemoryExportRepository : ICtfExportRepository
    {
        private readonly Dictionary<Guid, CtfExport> _items = [];

        public Task<CtfExport?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_items.GetValueOrDefault(id));

        public Task<IReadOnlyList<CtfExport>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<CtfExport>>(_items.Values.ToList());

        public Task AddAsync(CtfExport export, CancellationToken cancellationToken = default)
        {
            _items[export.Id] = export;
            return Task.CompletedTask;
        }
    }

    private sealed class InMemoryImportRepository : ICtfImportRepository
    {
        private readonly Dictionary<Guid, CtfImport> _items = [];

        public Task<CtfImport?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_items.GetValueOrDefault(id));

        public Task<IReadOnlyList<CtfImport>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<CtfImport>>(_items.Values.ToList());

        public Task AddAsync(CtfImport import, CancellationToken cancellationToken = default)
        {
            _items[import.Id] = import;
            return Task.CompletedTask;
        }

        public Task UpdateAsync(CtfImport import, CancellationToken cancellationToken = default)
        {
            _items[import.Id] = import;
            return Task.CompletedTask;
        }
    }

    private sealed class InMemoryS2SRepository : IS2STransferRepository
    {
        public Task<IReadOnlyList<S2STransfer>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<S2STransfer>>([]);

        public Task AddAsync(S2STransfer transfer, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }
}
