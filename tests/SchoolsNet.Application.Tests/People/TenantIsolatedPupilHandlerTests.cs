using Moq;
using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Application.People;
using SchoolsNet.Domain.People;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Application.Tests.People;

/// <summary>
/// SEC-01: a handler bound to school A's repository cannot read or write school B's pupils.
/// </summary>
public class TenantIsolatedPupilHandlerTests
{
    [Fact]
    public async Task Oak_handler_cannot_read_a_pupil_that_only_exists_in_river()
    {
        var oakPupil = Pupil.Create(PersonName.Create("Alice", "Oakley"), yearGroup: "Y3");
        var riverPupil = Pupil.Create(PersonName.Create("Bob", "Rivers"), yearGroup: "Y10");

        var oakRepo = new InMemoryPupilRepository();
        await oakRepo.AddAsync(oakPupil);
        var riverRepo = new InMemoryPupilRepository();
        await riverRepo.AddAsync(riverPupil);

        var oakHandler = new GetPupilHandler(ResolvedTenant(), AuthenticatedUser(), oakRepo);
        var riverHandler = new GetPupilHandler(ResolvedTenant(), AuthenticatedUser(), riverRepo);

        var oakOwn = await oakHandler.HandleAsync(new GetPupilQuery(oakPupil.Id));
        var oakCross = await oakHandler.HandleAsync(new GetPupilQuery(riverPupil.Id));
        var riverOwn = await riverHandler.HandleAsync(new GetPupilQuery(riverPupil.Id));

        Assert.True(oakOwn.Succeeded);
        Assert.Equal("Alice", oakOwn.Value!.GivenName);
        Assert.False(oakCross.Succeeded);
        Assert.Equal(AppErrorCodes.NotFound, oakCross.ErrorCode);
        Assert.True(riverOwn.Succeeded);
        Assert.Equal("Bob", riverOwn.Value!.GivenName);
    }

    [Fact]
    public async Task Creating_a_pupil_in_oak_does_not_write_to_river()
    {
        var oakRepo = new InMemoryPupilRepository();
        var riverRepo = new InMemoryPupilRepository();
        var audit = new Mock<IAuditWriter>();
        audit.Setup(a => a.WriteAsync(It.IsAny<Domain.Audit.AuditEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var handler = new CreatePupilHandler(ResolvedTenant(), AuthenticatedUser(), oakRepo, EmptyYears(), audit.Object);
        var created = await handler.HandleAsync(new CreatePupilCommand("Nia", "Oak"));

        Assert.True(created.Succeeded);
        Assert.NotNull(await oakRepo.GetByIdAsync(created.Value!.Id));
        Assert.Null(await riverRepo.GetByIdAsync(created.Value.Id));
    }

    [Fact]
    public async Task Create_pupil_accepts_status()
    {
        var repo = new InMemoryPupilRepository();
        var audit = new Mock<IAuditWriter>();
        audit.Setup(a => a.WriteAsync(It.IsAny<Domain.Audit.AuditEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var handler = new CreatePupilHandler(ResolvedTenant(), AuthenticatedUser(), repo, EmptyYears(), audit.Object);
        var created = await handler.HandleAsync(
            new CreatePupilCommand("Nia", "Oak", Status: PupilStatuses.Prospective));

        Assert.True(created.Succeeded);
        Assert.Equal(PupilStatuses.Prospective, created.Value!.Status);
    }

    private static ICurrentTenant ResolvedTenant()
    {
        var tenant = new Mock<ICurrentTenant>();
        tenant.SetupGet(t => t.IsResolved).Returns(true);
        tenant.SetupGet(t => t.TenantId).Returns(Guid.CreateVersion7());
        tenant.SetupGet(t => t.DatabaseName).Returns("school_oak");
        return tenant.Object;
    }

    private static ISchoolYearRepository EmptyYears() => new Mock<ISchoolYearRepository>().Object;

    private static ICurrentUser AuthenticatedUser()
    {
        var user = new Mock<ICurrentUser>();
        user.SetupGet(u => u.IsAuthenticated).Returns(true);
        user.SetupGet(u => u.UserId).Returns(Guid.CreateVersion7());
        user.SetupGet(u => u.Email).Returns("admin@oak.schools.local");
        user.SetupGet(u => u.Roles).Returns(["headteacher"]);
        return user.Object;
    }

    private sealed class InMemoryPupilRepository : IPupilRepository
    {
        private readonly Dictionary<Guid, Pupil> _pupils = [];
        private readonly List<PupilContactLink> _links = [];

        public Task<Pupil?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_pupils.GetValueOrDefault(id));

        public Task<Pupil?> GetByUpnAsync(string upn, CancellationToken cancellationToken = default) =>
            Task.FromResult(_pupils.Values.FirstOrDefault(p => p.Upn == upn));

        public Task<IReadOnlyList<Pupil>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Pupil>>(_pupils.Values.ToList());

        public Task<IReadOnlyList<Pupil>> ListByIdsAsync(
            IEnumerable<Guid> ids,
            CancellationToken cancellationToken = default)
        {
            var set = ids.ToHashSet();
            return Task.FromResult<IReadOnlyList<Pupil>>(_pupils.Values.Where(p => set.Contains(p.Id)).ToList());
        }

        public Task AddAsync(Pupil pupil, CancellationToken cancellationToken = default)
        {
            _pupils[pupil.Id] = pupil;
            return Task.CompletedTask;
        }

        public Task UpdateAsync(Pupil pupil, CancellationToken cancellationToken = default)
        {
            _pupils[pupil.Id] = pupil;
            return Task.CompletedTask;
        }

        public Task AddContactLinkAsync(PupilContactLink link, CancellationToken cancellationToken = default)
        {
            _links.Add(link);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<PupilContactLink>> GetContactLinksAsync(
            Guid pupilId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<PupilContactLink>>(_links.Where(l => l.PupilId == pupilId).ToList());
    }
}
