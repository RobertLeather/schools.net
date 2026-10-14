using Moq;
using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Application.Tenancy;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.Identity;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Tenancy;

namespace SchoolsNet.Application.Tests.Tenancy;

/// <summary>I18N-07: school admin can set the tenant default language.</summary>
public class UpdateTenantDefaultLanguageHandlerTests
{
    [Fact]
    public async Task Headteacher_updates_default_language()
    {
        var tenant = Tenant.Provision(TenantSlug.Create("oak"), "Oak Primary", SchoolPhase.Primary);
        var country = Country.Create("Cymru", "cy");
        tenant.SetCountry(country.Id);
        tenant.Activate();

        var language = Language.Create(country.Id, "Cymraeg", "cy");
        var languages = new Mock<ILanguageRepository>();
        languages.Setup(repository => repository.GetByCultureCodeAsync(
                country.Id,
                "cy",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(language);

        var tenants = new Mock<ITenantRepository>();
        tenants.Setup(t => t.GetByIdAsync(tenant.Id, It.IsAny<CancellationToken>())).ReturnsAsync(tenant);
        tenants.Setup(t => t.UpdateAsync(tenant, It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var audit = new Mock<IAuditWriter>();
        audit.Setup(a => a.WriteAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var handler = new UpdateTenantDefaultLanguageHandler(
            CurrentTenant(tenant),
            CurrentUser(RoleNames.Headteacher),
            tenants.Object,
            languages.Object,
            audit.Object);

        var result = await handler.HandleAsync(new UpdateTenantDefaultLanguageCommand("cy"));

        Assert.True(result.Succeeded);
        Assert.Equal("cy", result.Value!.DefaultLanguage);
        Assert.Equal("cy", tenant.DefaultLanguage);
    }

    [Fact]
    public async Task Teacher_is_forbidden_from_setting_tenant_language()
    {
        var tenant = Tenant.Provision(TenantSlug.Create("oak"), "Oak Primary", SchoolPhase.Primary);
        tenant.SetCountry(Guid.CreateVersion7());
        var handler = new UpdateTenantDefaultLanguageHandler(
            CurrentTenant(tenant),
            CurrentUser(RoleNames.Teacher),
            Mock.Of<ITenantRepository>(),
            Mock.Of<ILanguageRepository>(),
            Mock.Of<IAuditWriter>());

        var result = await handler.HandleAsync(new UpdateTenantDefaultLanguageCommand("es"));

        Assert.False(result.Succeeded);
        Assert.Equal(AppErrorCodes.Forbidden, result.ErrorCode);
    }

    private static ICurrentTenant CurrentTenant(Tenant tenant)
    {
        var current = new Mock<ICurrentTenant>();
        current.SetupGet(t => t.IsResolved).Returns(true);
        current.SetupGet(t => t.TenantId).Returns(tenant.Id);
        return current.Object;
    }

    private static ICurrentUser CurrentUser(string role)
    {
        var user = new Mock<ICurrentUser>();
        user.SetupGet(u => u.IsAuthenticated).Returns(true);
        user.SetupGet(u => u.UserId).Returns(Guid.CreateVersion7());
        user.SetupGet(u => u.Email).Returns("user@oak.schools.local");
        user.SetupGet(u => u.Roles).Returns([role]);
        return user.Object;
    }
}
