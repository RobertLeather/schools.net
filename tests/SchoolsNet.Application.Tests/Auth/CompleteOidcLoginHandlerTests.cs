using Moq;
using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Auth;
using SchoolsNet.Application.Common;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.Identity;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Application.Tests.Auth;

/// <summary>SEC-03: live OIDC callback completes into a Redis session.</summary>
public sealed class CompleteOidcLoginHandlerTests
{
    [Fact]
    public async Task Complete_fails_when_state_is_unknown()
    {
        var states = new Mock<IOidcLoginStateStore>();
        states.Setup(s => s.TakeAsync("missing", It.IsAny<CancellationToken>()))
            .ReturnsAsync((OidcLoginState?)null);

        var handler = new CompleteOidcLoginHandler(
            Mock.Of<ISchoolUserRepository>(),
            Mock.Of<IOidcProtocolClient>(),
            states.Object,
            Mock.Of<ISessionStore>(),
            Mock.Of<IAuditWriter>());

        var result = await handler.HandleAsync(new CompleteOidcLoginCommand("code", "missing"));

        Assert.False(result.Succeeded);
        Assert.Equal(AppErrorCodes.OidcInvalidState, result.ErrorCode);
    }

    [Fact]
    public async Task Complete_signs_in_existing_user_and_creates_session()
    {
        var tenantId = Guid.CreateVersion7();
        var config = IdpConfig.Create(
            IdpProviderType.Oidc,
            "Sandbox IdP",
            "http://localhost:8082",
            "schoolsnet-dev");

        var loginState = new OidcLoginState(
            "state-1",
            tenantId,
            "oak",
            config.Id,
            "verifier",
            "nonce-1",
            "http://localhost:8080/api/v1/auth/oidc/callback",
            "/mis",
            DateTimeOffset.UtcNow.AddMinutes(5));

        var states = new Mock<IOidcLoginStateStore>();
        states.Setup(s => s.TakeAsync("state-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(loginState);

        var user = UserAccount.CreateLocal("admin@oak.schools.local", "Oak Admin", "hash");
        user.AssignRole(RoleNames.Headteacher);

        var users = new Mock<ISchoolUserRepository>();
        users.Setup(u => u.GetIdpConfigByIdAsync(config.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(config);
        users.Setup(u => u.GetByEmailAsync("admin@oak.schools.local", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        users.Setup(u => u.UpdateAsync(user, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var oidc = new Mock<IOidcProtocolClient>();
        oidc.Setup(o => o.ExchangeAuthorizationCodeAsync(It.IsAny<OidcCodeExchangeRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success(new OidcUserClaims("sub", "admin@oak.schools.local", "Oak Admin")));

        var sessions = new Mock<ISessionStore>();
        sessions.Setup(s => s.CreateAsync(
                user.Id,
                tenantId,
                user.Email,
                user.DisplayName,
                It.IsAny<IReadOnlyList<string>>(),
                user.PreferredLanguage,
                LoginHandler.SessionLifetime,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SessionRecord(
                "sess-oidc",
                user.Id,
                tenantId,
                user.Email,
                user.DisplayName,
                [RoleNames.Headteacher],
                "en",
                DateTimeOffset.UtcNow.AddHours(8)));

        var audit = new Mock<IAuditWriter>();
        audit.Setup(a => a.WriteAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var handler = new CompleteOidcLoginHandler(users.Object, oidc.Object, states.Object, sessions.Object, audit.Object);
        var result = await handler.HandleAsync(new CompleteOidcLoginCommand("auth-code", "state-1"));

        Assert.True(result.Succeeded);
        Assert.Equal("sess-oidc", result.Value!.Session.SessionId);
        Assert.Equal("oak", result.Value.TenantSlug);
        Assert.Equal("/mis", result.Value.ReturnPath);
        users.Verify(u => u.AddAsync(It.IsAny<UserAccount>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Complete_provisions_unknown_email_as_staff()
    {
        var tenantId = Guid.CreateVersion7();
        var config = IdpConfig.Create(
            IdpProviderType.Oidc,
            "Sandbox IdP",
            "http://localhost:8082",
            "schoolsnet-dev");

        var loginState = new OidcLoginState(
            "state-2",
            tenantId,
            "oak",
            config.Id,
            "verifier",
            "nonce-2",
            "http://localhost:8080/api/v1/auth/oidc/callback",
            "/mis",
            DateTimeOffset.UtcNow.AddMinutes(5));

        var states = new Mock<IOidcLoginStateStore>();
        states.Setup(s => s.TakeAsync("state-2", It.IsAny<CancellationToken>()))
            .ReturnsAsync(loginState);

        var staffRole = SchoolRole.Create(RoleNames.Staff, "General school staff member.");

        var users = new Mock<ISchoolUserRepository>();
        users.Setup(u => u.GetIdpConfigByIdAsync(config.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(config);
        users.Setup(u => u.GetByEmailAsync("new.sso@oak.schools.local", It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserAccount?)null);
        users.Setup(u => u.AddAsync(It.IsAny<UserAccount>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        users.Setup(u => u.GetRoleByNameAsync(RoleNames.Staff, It.IsAny<CancellationToken>()))
            .ReturnsAsync(staffRole);
        users.Setup(u => u.AddRoleAssignmentAsync(It.IsAny<UserRoleAssignment>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        users.Setup(u => u.UpdateAsync(It.IsAny<UserAccount>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        users.Setup(u => u.GetRoleAssignmentsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<UserRoleAssignment>());

        var oidc = new Mock<IOidcProtocolClient>();
        oidc.Setup(o => o.ExchangeAuthorizationCodeAsync(It.IsAny<OidcCodeExchangeRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success(new OidcUserClaims("sub-new", "new.sso@oak.schools.local", "New SSO")));

        var sessions = new Mock<ISessionStore>();
        sessions.Setup(s => s.CreateAsync(
                It.IsAny<Guid>(),
                tenantId,
                "new.sso@oak.schools.local",
                "New SSO",
                It.IsAny<IReadOnlyList<string>>(),
                It.IsAny<string>(),
                LoginHandler.SessionLifetime,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SessionRecord(
                "sess-new",
                Guid.CreateVersion7(),
                tenantId,
                "new.sso@oak.schools.local",
                "New SSO",
                [RoleNames.Staff],
                "en",
                DateTimeOffset.UtcNow.AddHours(8)));

        var audit = new Mock<IAuditWriter>();
        audit.Setup(a => a.WriteAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var handler = new CompleteOidcLoginHandler(
            users.Object,
            oidc.Object,
            states.Object,
            sessions.Object,
            audit.Object);

        var result = await handler.HandleAsync(new CompleteOidcLoginCommand("auth-code", "state-2"));

        Assert.True(result.Succeeded);
        users.Verify(u => u.AddAsync(It.Is<UserAccount>(a => a.Email == "new.sso@oak.schools.local" && a.PasswordHash == null), It.IsAny<CancellationToken>()), Times.Once);
        users.Verify(u => u.AddRoleAssignmentAsync(It.IsAny<UserRoleAssignment>(), It.IsAny<CancellationToken>()), Times.Once);
    }
}
