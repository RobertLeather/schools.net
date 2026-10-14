using Moq;
using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Tenancy;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Tenancy;

namespace SchoolsNet.Application.Tests.Tenancy;

public sealed class UpdateTenantCountryHandlerTests
{
    [Fact]
    public async Task Update_sets_country_and_moves_default_to_a_language_in_that_country()
    {
        var tenant = Tenant.Provision(
            TenantSlug.Create("oak"),
            "Oak Primary",
            SchoolPhase.Primary,
            defaultLanguage: "cy");
        var country = Country.Create("España", "es");
        var language = Language.Create(country.Id, "Español", "es");

        var currentTenant = new Mock<ICurrentTenant>();
        currentTenant.SetupGet(value => value.IsResolved).Returns(true);
        currentTenant.SetupGet(value => value.TenantId).Returns(tenant.Id);
        var currentUser = new Mock<ICurrentUser>();
        currentUser.SetupGet(value => value.IsAuthenticated).Returns(true);
        currentUser.SetupGet(value => value.UserId).Returns(Guid.CreateVersion7());
        currentUser.SetupGet(value => value.Email).Returns("admin@oak.schools.local");
        currentUser.SetupGet(value => value.Roles).Returns(["headteacher"]);

        var tenants = new Mock<ITenantRepository>();
        tenants.Setup(repo => repo.GetByIdAsync(tenant.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(tenant);
        var countries = new Mock<ICountryRepository>();
        countries.Setup(repo => repo.GetByIdAsync(country.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(country);
        var languages = new Mock<ILanguageRepository>();
        languages.Setup(repo => repo.ListByCountryIdAsync(country.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyList<Language>)[language]);
        var audit = new Mock<IAuditWriter>();

        var handler = new UpdateTenantCountryHandler(
            currentTenant.Object,
            currentUser.Object,
            tenants.Object,
            countries.Object,
            languages.Object,
            audit.Object);

        var result = await handler.HandleAsync(new UpdateTenantCountryCommand(country.Id));

        Assert.True(result.Succeeded);
        Assert.Equal(country.Id, result.Value!.CountryId);
        Assert.Equal("es", result.Value.DefaultLanguage);
        tenants.Verify(repo => repo.UpdateAsync(tenant, It.IsAny<CancellationToken>()), Times.Once);
        audit.Verify(writer => writer.WriteAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()), Times.Once);
    }
}
