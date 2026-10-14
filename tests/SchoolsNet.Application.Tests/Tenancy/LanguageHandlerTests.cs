using Moq;
using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Application.Tenancy;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Tenancy;

namespace SchoolsNet.Application.Tests.Tenancy;

public sealed class LanguageHandlerTests
{
    [Fact]
    public async Task Create_uses_existing_country_guid_and_generates_language_guid()
    {
        var countries = new InMemoryCountryRepository();
        var country = Country.Create("Cymru", "cy");
        await countries.AddAsync(country);
        var languages = new InMemoryLanguageRepository();
        var handler = new CreateLanguageHandler(
            ResolvedTenant(),
            AuthenticatedUser(),
            countries,
            languages,
            Audit());

        var result = await handler.HandleAsync(new CreateLanguageCommand(country.Id, " Cymraeg ", "cy"));

        Assert.True(result.Succeeded);
        Assert.NotEqual(Guid.Empty, result.Value!.Id);
        Assert.NotEqual(country.Id, result.Value.Id);
        Assert.Equal(country.Id, result.Value.CountryId);
        Assert.Equal("Cymraeg", result.Value.Name);
    }

    [Fact]
    public async Task Create_rejects_country_id_not_present_in_country_table()
    {
        var handler = new CreateLanguageHandler(
            ResolvedTenant(),
            AuthenticatedUser(),
            new InMemoryCountryRepository(),
            new InMemoryLanguageRepository(),
            Audit());

        var result = await handler.HandleAsync(new CreateLanguageCommand(Guid.CreateVersion7(), "English", "en"));

        Assert.False(result.Succeeded);
        Assert.Equal(AppErrorCodes.NotFound, result.ErrorCode);
    }

    [Fact]
    public async Task Create_rejects_duplicate_name_for_the_same_country()
    {
        var countries = new InMemoryCountryRepository();
        var country = Country.Create("Bulgaria", "bg");
        await countries.AddAsync(country);
        var languages = new InMemoryLanguageRepository();
        await languages.AddAsync(Language.Create(country.Id, "Български", "bg"));
        var handler = new CreateLanguageHandler(
            ResolvedTenant(),
            AuthenticatedUser(),
            countries,
            languages,
            Audit());

        var result = await handler.HandleAsync(new CreateLanguageCommand(country.Id, "Bulgarian (alternate)", "bg"));

        Assert.False(result.Succeeded);
        Assert.Equal(AppErrorCodes.Conflict, result.ErrorCode);
    }

    private static ICurrentTenant ResolvedTenant()
    {
        var tenant = new Mock<ICurrentTenant>();
        tenant.SetupGet(value => value.IsResolved).Returns(true);
        return tenant.Object;
    }

    private static ICurrentUser AuthenticatedUser()
    {
        var user = new Mock<ICurrentUser>();
        user.SetupGet(value => value.IsAuthenticated).Returns(true);
        user.SetupGet(value => value.UserId).Returns(Guid.CreateVersion7());
        user.SetupGet(value => value.Email).Returns("admin@school.local");
        return user.Object;
    }

    private static IAuditWriter Audit()
    {
        var audit = new Mock<IAuditWriter>();
        audit.Setup(value => value.WriteAsync(
                It.IsAny<Domain.Audit.AuditEvent>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        return audit.Object;
    }

    private sealed class InMemoryCountryRepository : ICountryRepository
    {
        private readonly Dictionary<Guid, Country> _countries = [];

        public Task<Country?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_countries.GetValueOrDefault(id));

        public Task<Country?> GetByNameAsync(string name, CancellationToken cancellationToken = default) =>
            Task.FromResult(_countries.Values.FirstOrDefault(country =>
                !country.IsDeleted && string.Equals(country.Name, name.Trim(), StringComparison.OrdinalIgnoreCase)));

        public Task<IReadOnlyList<Country>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Country>>(_countries.Values.ToList());

        public Task AddAsync(Country country, CancellationToken cancellationToken = default)
        {
            _countries[country.Id] = country;
            return Task.CompletedTask;
        }

        public Task UpdateAsync(Country country, CancellationToken cancellationToken = default) =>
            AddAsync(country, cancellationToken);
    }

    private sealed class InMemoryLanguageRepository : ILanguageRepository
    {
        private readonly Dictionary<Guid, Language> _languages = [];

        public Task<Language?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_languages.GetValueOrDefault(id));

        public Task<Language?> GetByNameAsync(
            Guid countryId,
            string name,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(_languages.Values.FirstOrDefault(language =>
                !language.IsDeleted
                && language.CountryId == countryId
                && string.Equals(language.Name, name.Trim(), StringComparison.OrdinalIgnoreCase)));

        public Task<Language?> GetByCultureCodeAsync(
            Guid countryId,
            string cultureCode,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(_languages.Values.FirstOrDefault(language =>
                !language.IsDeleted
                && language.CountryId == countryId
                && string.Equals(language.CultureCode, cultureCode.Trim(), StringComparison.OrdinalIgnoreCase)));

        public Task<IReadOnlyList<Language>> ListByCountryIdAsync(
            Guid countryId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Language>>(_languages.Values
                .Where(language => language.CountryId == countryId)
                .ToList());

        public Task<IReadOnlyList<Language>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Language>>(_languages.Values.ToList());

        public Task AddAsync(Language language, CancellationToken cancellationToken = default)
        {
            _languages[language.Id] = language;
            return Task.CompletedTask;
        }

        public Task UpdateAsync(Language language, CancellationToken cancellationToken = default) =>
            AddAsync(language, cancellationToken);
    }
}
