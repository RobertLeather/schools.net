using Moq;
using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Application.People;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.People;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Tenancy;

namespace SchoolsNet.Application.Tests.People;

public sealed class CreatePupilYearHandlerTests
{
    [Fact]
    public async Task Create_stores_year_id_when_year_belongs_to_school_country()
    {
        var countryId = Guid.CreateVersion7();
        var year = SchoolYear.Create(countryId, "Year 3", 5);
        var repo = new InMemoryPupilRepository();
        var years = new Mock<ISchoolYearRepository>();
        years.Setup(repository => repository.GetByIdAsync(year.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(year);
        var handler = new CreatePupilHandler(
            ResolvedTenant(countryId),
            AuthenticatedUser(),
            repo,
            years.Object,
            Audit());

        var created = await handler.HandleAsync(new CreatePupilCommand("Nia", "Oak", YearId: year.Id));

        Assert.True(created.Succeeded);
        Assert.Equal(year.Id, created.Value!.YearId);
        Assert.Equal("Year 3", created.Value.YearGroup);
        var stored = await repo.GetByIdAsync(created.Value.Id);
        Assert.Equal(year.Id, stored!.YearId);
    }

    [Fact]
    public async Task Create_rejects_year_from_another_country()
    {
        var schoolCountryId = Guid.CreateVersion7();
        var year = SchoolYear.Create(Guid.CreateVersion7(), "Year 3", 5);
        var years = new Mock<ISchoolYearRepository>();
        years.Setup(repository => repository.GetByIdAsync(year.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(year);
        var handler = new CreatePupilHandler(
            ResolvedTenant(schoolCountryId),
            AuthenticatedUser(),
            new InMemoryPupilRepository(),
            years.Object,
            Audit());

        var created = await handler.HandleAsync(new CreatePupilCommand("Nia", "Oak", YearId: year.Id));

        Assert.False(created.Succeeded);
        Assert.Equal(AppErrorCodes.ValidationFailed, created.ErrorCode);
    }

    private static ICurrentTenant ResolvedTenant(Guid countryId)
    {
        var tenant = new Mock<ICurrentTenant>();
        tenant.SetupGet(t => t.IsResolved).Returns(true);
        tenant.SetupGet(t => t.TenantId).Returns(Guid.CreateVersion7());
        tenant.SetupGet(t => t.DatabaseName).Returns("school_oak");
        tenant.SetupGet(t => t.CountryId).Returns(countryId);
        return tenant.Object;
    }

    private static ICurrentUser AuthenticatedUser()
    {
        var user = new Mock<ICurrentUser>();
        user.SetupGet(u => u.IsAuthenticated).Returns(true);
        user.SetupGet(u => u.UserId).Returns(Guid.CreateVersion7());
        user.SetupGet(u => u.Email).Returns("admin@oak.schools.local");
        user.SetupGet(u => u.Roles).Returns(["headteacher"]);
        return user.Object;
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
        private readonly Dictionary<Guid, Pupil> _pupils = [];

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

        public Task AddContactLinkAsync(PupilContactLink link, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task<IReadOnlyList<PupilContactLink>> GetContactLinksAsync(
            Guid pupilId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<PupilContactLink>>([]);
    }
}
