using Moq;
using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Auth;
using SchoolsNet.Application.Common;
using SchoolsNet.Domain.Identity;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Application.Tests.Auth;

/// <summary>SEC-03: live OIDC start path.</summary>
public sealed class StartOidcLoginHandlerTests
{
    [Fact]
    public async Task Start_fails_when_tenant_not_resolved()
    {
        var tenant = new Mock<ICurrentTenant>();
        tenant.SetupGet(t => t.IsResolved).Returns(false);

        var handler = new StartOidcLoginHandler(
            tenant.Object,
            Mock.Of<ISchoolUserRepository>(),
            Mock.Of<IOidcProtocolClient>(),
            Mock.Of<IOidcLoginStateStore>());

        var result = await handler.HandleAsync(
            new StartOidcLoginCommand(null, "http://localhost:8080/api/v1/auth/oidc/callback", "/app"));

        Assert.False(result.Succeeded);
        Assert.Equal(AppErrorCodes.TenantNotResolved, result.ErrorCode);
    }

    [Fact]
    public async Task Start_fails_when_no_enabled_oidc_provider_exists()
    {
        var users = new Mock<ISchoolUserRepository>();
        users.Setup(u => u.ListIdpConfigsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<IdpConfig>());

        var handler = new StartOidcLoginHandler(
            ResolvedTenant(),
            users.Object,
            Mock.Of<IOidcProtocolClient>(),
            Mock.Of<IOidcLoginStateStore>());

        var result = await handler.HandleAsync(
            new StartOidcLoginCommand(null, "http://localhost:8080/api/v1/auth/oidc/callback", "/app"));

        Assert.False(result.Succeeded);
        Assert.Equal(AppErrorCodes.OidcNotConfigured, result.ErrorCode);
    }

    [Fact]
    public async Task Start_saves_state_and_returns_authorization_url()
    {
        var config = IdpConfig.Create(
            IdpProviderType.Oidc,
            "Sandbox IdP",
            "http://localhost:8082",
            "schoolsnet-dev");

        var users = new Mock<ISchoolUserRepository>();
        users.Setup(u => u.ListIdpConfigsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([config]);

        const string authorizeUrl = "http://localhost:8082/authorize?client_id=schoolsnet-dev&scope=openid%20profile%20email";
        var oidc = new Mock<IOidcProtocolClient>();
        oidc.Setup(o => o.BuildAuthorizationUrlAsync(It.IsAny<OidcAuthorizationRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success(authorizeUrl));

        var states = new Mock<IOidcLoginStateStore>();
        states.Setup(s => s.SaveAsync(It.IsAny<OidcLoginState>(), StartOidcLoginHandler.StateLifetime, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var handler = new StartOidcLoginHandler(ResolvedTenant(), users.Object, oidc.Object, states.Object);

        var result = await handler.HandleAsync(
            new StartOidcLoginCommand(config.Id, "http://localhost:8080/api/v1/auth/oidc/callback", "/app/pupils"));

        Assert.True(result.Succeeded);
        Assert.Equal(authorizeUrl, result.Value);
        states.Verify(s => s.SaveAsync(
            It.Is<OidcLoginState>(st =>
                st.IdpConfigId == config.Id
                && st.TenantSlug == "oak"
                && st.ReturnPath == "/app/pupils"),
            StartOidcLoginHandler.StateLifetime,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(null, "/app")]
    [InlineData("", "/app")]
    [InlineData("/app/staff", "/app/staff")]
    [InlineData("//evil", "/app")]
    [InlineData("https://evil.example", "/app")]
    public void Return_path_is_restricted_to_site_relative_paths(string? input, string expected)
    {
        Assert.Equal(expected, StartOidcLoginHandler.NormaliseReturnPath(input));
    }

    private static ICurrentTenant ResolvedTenant()
    {
        var tenant = new Mock<ICurrentTenant>();
        tenant.SetupGet(t => t.IsResolved).Returns(true);
        tenant.SetupGet(t => t.TenantId).Returns(Guid.CreateVersion7());
        tenant.SetupGet(t => t.Slug).Returns("oak");
        tenant.SetupGet(t => t.DatabaseName).Returns("school_oak");
        return tenant.Object;
    }
}
