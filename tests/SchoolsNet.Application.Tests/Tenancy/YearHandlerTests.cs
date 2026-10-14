using Moq;
using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Application.Tenancy;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Tenancy;

namespace SchoolsNet.Application.Tests.Tenancy;

public sealed class YearHandlerTests
{
    [Fact]
    public async Task Create_checks_country_and_persists_year()
    {
        var country = Country.Create("England", "en");
        var countries = new Mock<ICountryRepository>();
        countries.Setup(repository => repository.GetByIdAsync(country.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(country);
        var years = new Mock<ISchoolYearRepository>();
        years.Setup(repository => repository.GetByNameAsync(country.Id, "Reception", It.IsAny<CancellationToken>()))
            .ReturnsAsync((SchoolYear?)null);
        years.Setup(repository => repository.GetBySequenceAsync(country.Id, 2, It.IsAny<CancellationToken>()))
            .ReturnsAsync((SchoolYear?)null);
        var handler = new CreateYearHandler(ResolvedTenant(), AuthenticatedUser(), countries.Object, years.Object, Audit());

        var result = await handler.HandleAsync(new CreateYearCommand(country.Id, " Reception ", 2));

        Assert.True(result.Succeeded);
        Assert.NotEqual(Guid.Empty, result.Value!.YearId);
        Assert.Equal(country.Id, result.Value.CountryId);
        Assert.Equal("Reception", result.Value.Name);
        Assert.Equal(2, result.Value.Sequence);
        years.Verify(repository => repository.AddAsync(
            It.Is<SchoolYear>(year => year.CountryId == country.Id && year.Name == "Reception" && year.Sequence == 2),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Create_rejects_duplicate_name_or_sequence()
    {
        var country = Country.Create("England", "en");
        var countries = new Mock<ICountryRepository>();
        countries.Setup(repository => repository.GetByIdAsync(country.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(country);
        var years = new Mock<ISchoolYearRepository>();
        years.Setup(repository => repository.GetByNameAsync(country.Id, "Reception", It.IsAny<CancellationToken>()))
            .ReturnsAsync(SchoolYear.Create(country.Id, "Reception", 2));
        var handler = new CreateYearHandler(ResolvedTenant(), AuthenticatedUser(), countries.Object, years.Object, Audit());

        var result = await handler.HandleAsync(new CreateYearCommand(country.Id, "Reception", 3));

        Assert.False(result.Succeeded);
        Assert.Equal(AppErrorCodes.Conflict, result.ErrorCode);
        years.Verify(repository => repository.AddAsync(It.IsAny<SchoolYear>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task List_filters_by_country_and_preserves_sequence_order()
    {
        var countryId = Guid.CreateVersion7();
        var years = new Mock<ISchoolYearRepository>();
        years.Setup(repository => repository.ListByCountryIdAsync(countryId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyList<SchoolYear>)
            [
                SchoolYear.Create(countryId, "Nursery", 1),
                SchoolYear.Create(countryId, "Reception", 2)
            ]);
        var handler = new ListYearsHandler(ResolvedTenant(), AuthenticatedUser(), years.Object);

        var result = await handler.HandleAsync(new ListYearsQuery(countryId));

        Assert.True(result.Succeeded);
        Assert.Equal(["Nursery", "Reception"], result.Value!.Select(year => year.Name));
        years.Verify(repository => repository.ListByCountryIdAsync(countryId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Update_changes_school_year_details()
    {
        var country = Country.Create("England", "en");
        var year = SchoolYear.Create(country.Id, "Nursery", 1);
        var countries = new Mock<ICountryRepository>();
        countries.Setup(repository => repository.GetByIdAsync(country.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(country);
        var years = new Mock<ISchoolYearRepository>();
        years.Setup(repository => repository.GetByIdAsync(year.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(year);
        years.Setup(repository => repository.GetByNameAsync(country.Id, "Reception", It.IsAny<CancellationToken>()))
            .ReturnsAsync((SchoolYear?)null);
        years.Setup(repository => repository.GetBySequenceAsync(country.Id, 2, It.IsAny<CancellationToken>()))
            .ReturnsAsync((SchoolYear?)null);
        var handler = new UpdateYearHandler(
            ResolvedTenant(),
            AuthenticatedUser(),
            countries.Object,
            years.Object,
            Audit());

        var result = await handler.HandleAsync(new UpdateYearCommand(year.Id, country.Id, "Reception", 2));

        Assert.True(result.Succeeded);
        Assert.Equal("Reception", year.Name);
        Assert.Equal(2, year.Sequence);
        years.Verify(repository => repository.UpdateAsync(year, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Delete_soft_deletes_school_year()
    {
        var year = SchoolYear.Create(Guid.CreateVersion7(), "Nursery", 1);
        var years = new Mock<ISchoolYearRepository>();
        years.Setup(repository => repository.GetByIdAsync(year.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(year);
        var handler = new DeleteYearHandler(ResolvedTenant(), AuthenticatedUser(), years.Object, Audit());

        var result = await handler.HandleAsync(new DeleteYearCommand(year.Id));

        Assert.True(result.Succeeded);
        Assert.True(year.IsDeleted);
        years.Verify(repository => repository.UpdateAsync(year, It.IsAny<CancellationToken>()), Times.Once);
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
        audit.Setup(writer => writer.WriteAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        return audit.Object;
    }
}
