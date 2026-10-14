using Moq;
using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Application.Tenancy;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Tenancy;

namespace SchoolsNet.Application.Tests.Tenancy;

public sealed class CountryHandlerTests
{
    [Fact]
    public async Task Create_persists_country_and_returns_dto()
    {
        var repo = new InMemoryCountryRepository();
        var handler = new CreateCountryHandler(ResolvedTenant(), AuthenticatedUser(), repo, Audit());

        var result = await handler.HandleAsync(new CreateCountryCommand("  Wales  ", " GB "));

        Assert.True(result.Succeeded);
        Assert.Equal("Wales", result.Value!.Name);
        Assert.Equal("GB", result.Value.CountryCode);
        Assert.NotEqual(Guid.Empty, result.Value.Id);
        Assert.NotNull(await repo.GetByIdAsync(result.Value.Id));
    }

    [Fact]
    public async Task Create_rejects_duplicate_name_ignoring_case()
    {
        var repo = new InMemoryCountryRepository();
        await repo.AddAsync(Country.Create("Wales", "GB"));
        var handler = new CreateCountryHandler(ResolvedTenant(), AuthenticatedUser(), repo, Audit());

        var result = await handler.HandleAsync(new CreateCountryCommand("wales", "GB"));

        Assert.False(result.Succeeded);
        Assert.Equal(AppErrorCodes.Conflict, result.ErrorCode);
    }

    [Fact]
    public async Task Create_rejects_blank_name()
    {
        var handler = new CreateCountryHandler(
            ResolvedTenant(),
            AuthenticatedUser(),
            new InMemoryCountryRepository(),
            Audit());

        var result = await handler.HandleAsync(new CreateCountryCommand(" ", "GB"));

        Assert.False(result.Succeeded);
        Assert.Equal(AppErrorCodes.ValidationFailed, result.ErrorCode);
    }

    [Fact]
    public async Task List_returns_non_deleted_countries()
    {
        var repo = new InMemoryCountryRepository();
        var wales = Country.Create("Wales", "GB");
        var england = Country.Create("England", "GB");
        england.SoftDelete();
        await repo.AddAsync(wales);
        await repo.AddAsync(england);
        var handler = new ListCountriesHandler(ResolvedTenant(), AuthenticatedUser(), repo);

        var result = await handler.HandleAsync(new ListCountriesQuery());

        Assert.True(result.Succeeded);
        var names = result.Value!.Select(c => c.Name).ToList();
        Assert.Contains("Wales", names);
        Assert.DoesNotContain("England", names);
    }

    [Fact]
    public async Task Get_returns_country()
    {
        var repo = new InMemoryCountryRepository();
        var country = Country.Create("Scotland", "GB");
        await repo.AddAsync(country);
        var handler = new GetCountryHandler(ResolvedTenant(), AuthenticatedUser(), repo);

        var result = await handler.HandleAsync(new GetCountryQuery(country.Id));

        Assert.True(result.Succeeded);
        Assert.Equal("Scotland", result.Value!.Name);
    }

    [Fact]
    public async Task Get_returns_not_found_for_deleted()
    {
        var repo = new InMemoryCountryRepository();
        var country = Country.Create("Scotland", "GB");
        country.SoftDelete();
        await repo.AddAsync(country);
        var handler = new GetCountryHandler(ResolvedTenant(), AuthenticatedUser(), repo);

        var result = await handler.HandleAsync(new GetCountryQuery(country.Id));

        Assert.False(result.Succeeded);
        Assert.Equal(AppErrorCodes.NotFound, result.ErrorCode);
    }

    [Fact]
    public async Task Update_renames_country()
    {
        var repo = new InMemoryCountryRepository();
        var country = Country.Create("Wales", "GB");
        await repo.AddAsync(country);
        var handler = new UpdateCountryHandler(ResolvedTenant(), AuthenticatedUser(), repo, Audit());

        var result = await handler.HandleAsync(new UpdateCountryCommand(country.Id, "  Cymru  ", " CY "));

        Assert.True(result.Succeeded);
        Assert.Equal("Cymru", result.Value!.Name);
        Assert.Equal("CY", result.Value.CountryCode);
        Assert.Equal("Cymru", (await repo.GetByIdAsync(country.Id))!.Name);
        Assert.Equal("CY", (await repo.GetByIdAsync(country.Id))!.CountryCode);
    }

    [Fact]
    public async Task Update_rejects_name_taken_by_another_country()
    {
        var repo = new InMemoryCountryRepository();
        var wales = Country.Create("Wales", "GB");
        var england = Country.Create("England", "GB");
        await repo.AddAsync(wales);
        await repo.AddAsync(england);
        var handler = new UpdateCountryHandler(ResolvedTenant(), AuthenticatedUser(), repo, Audit());

        var result = await handler.HandleAsync(new UpdateCountryCommand(wales.Id, "England", "GB"));

        Assert.False(result.Succeeded);
        Assert.Equal(AppErrorCodes.Conflict, result.ErrorCode);
        Assert.Equal("Wales", (await repo.GetByIdAsync(wales.Id))!.Name);
    }

    [Fact]
    public async Task Delete_soft_deletes_country()
    {
        var repo = new InMemoryCountryRepository();
        var country = Country.Create("Wales", "GB");
        await repo.AddAsync(country);
        var handler = new DeleteCountryHandler(ResolvedTenant(), AuthenticatedUser(), repo, Audit());

        var result = await handler.HandleAsync(new DeleteCountryCommand(country.Id));

        Assert.True(result.Succeeded);
        Assert.True((await repo.GetByIdAsync(country.Id))!.IsDeleted);
    }

    [Fact]
    public async Task Delete_returns_not_found_when_missing()
    {
        var handler = new DeleteCountryHandler(
            ResolvedTenant(),
            AuthenticatedUser(),
            new InMemoryCountryRepository(),
            Audit());

        var result = await handler.HandleAsync(new DeleteCountryCommand(Guid.CreateVersion7()));

        Assert.False(result.Succeeded);
        Assert.Equal(AppErrorCodes.NotFound, result.ErrorCode);
    }

    [Fact]
    public async Task Create_requires_authentication()
    {
        var handler = new CreateCountryHandler(
            ResolvedTenant(),
            UnauthenticatedUser(),
            new InMemoryCountryRepository(),
            Audit());

        var result = await handler.HandleAsync(new CreateCountryCommand("Wales", "GB"));

        Assert.False(result.Succeeded);
        Assert.Equal(AppErrorCodes.Unauthorized, result.ErrorCode);
    }

    [Fact]
    public async Task Create_requires_tenant()
    {
        var handler = new CreateCountryHandler(
            UnresolvedTenant(),
            AuthenticatedUser(),
            new InMemoryCountryRepository(),
            Audit());

        var result = await handler.HandleAsync(new CreateCountryCommand("Wales", "GB"));

        Assert.False(result.Succeeded);
        Assert.Equal(AppErrorCodes.TenantNotResolved, result.ErrorCode);
    }

    private static ICurrentTenant ResolvedTenant()
    {
        var tenant = new Mock<ICurrentTenant>();
        tenant.SetupGet(t => t.IsResolved).Returns(true);
        tenant.SetupGet(t => t.TenantId).Returns(Guid.CreateVersion7());
        tenant.SetupGet(t => t.DatabaseName).Returns("school_oak");
        return tenant.Object;
    }

    private static ICurrentTenant UnresolvedTenant()
    {
        var tenant = new Mock<ICurrentTenant>();
        tenant.SetupGet(t => t.IsResolved).Returns(false);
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

    private static ICurrentUser UnauthenticatedUser()
    {
        var user = new Mock<ICurrentUser>();
        user.SetupGet(u => u.IsAuthenticated).Returns(false);
        return user.Object;
    }

    private static IAuditWriter Audit()
    {
        var audit = new Mock<IAuditWriter>();
        audit.Setup(a => a.WriteAsync(It.IsAny<Domain.Audit.AuditEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        return audit.Object;
    }

    private sealed class InMemoryCountryRepository : ICountryRepository
    {
        private readonly Dictionary<Guid, Country> _countries = [];

        public Task<Country?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_countries.GetValueOrDefault(id));

        public Task<Country?> GetByNameAsync(string name, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return Task.FromResult<Country?>(null);
            }

            var normalised = name.Trim();
            var match = _countries.Values.FirstOrDefault(c =>
                !c.IsDeleted && string.Equals(c.Name, normalised, StringComparison.OrdinalIgnoreCase));
            return Task.FromResult(match);
        }

        public Task<IReadOnlyList<Country>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Country>>(_countries.Values.OrderBy(c => c.Name).ToList());

        public Task AddAsync(Country country, CancellationToken cancellationToken = default)
        {
            _countries[country.Id] = country;
            return Task.CompletedTask;
        }

        public Task UpdateAsync(Country country, CancellationToken cancellationToken = default)
        {
            _countries[country.Id] = country;
            return Task.CompletedTask;
        }
    }
}
