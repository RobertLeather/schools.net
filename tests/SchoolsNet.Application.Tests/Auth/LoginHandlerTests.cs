using Moq;
using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Auth;
using SchoolsNet.Application.Common;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.Identity;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Application.Tests.Auth;

public class LoginHandlerTests
{
    [Fact]
    public async Task Login_fails_when_tenant_not_resolved()
    {
        var tenant = new Mock<ICurrentTenant>();
        tenant.SetupGet(t => t.IsResolved).Returns(false);

        var handler = new LoginHandler(
            tenant.Object,
            Mock.Of<ISchoolUserRepository>(),
            Mock.Of<IPasswordHasher>(),
            Mock.Of<ISessionStore>(),
            Mock.Of<IAuditWriter>());

        var result = await handler.HandleAsync(new LoginCommand("a@b.c", "pw"));

        Assert.False(result.Succeeded);
        Assert.Equal(AppErrorCodes.TenantNotResolved, result.ErrorCode);
    }

    [Fact]
    public async Task Login_succeeds_and_creates_session()
    {
        var tenantId = Guid.CreateVersion7();
        var tenant = new Mock<ICurrentTenant>();
        tenant.SetupGet(t => t.IsResolved).Returns(true);
        tenant.SetupGet(t => t.TenantId).Returns(tenantId);

        var user = UserAccount.CreateLocal("admin@oak.schools.local", "Admin", "hash", "en");
        user.AssignRole(RoleNames.Headteacher);

        var users = new Mock<ISchoolUserRepository>();
        users.Setup(u => u.GetByEmailAsync("admin@oak.schools.local", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        users.Setup(u => u.UpdateAsync(user, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var hasher = new Mock<IPasswordHasher>();
        hasher.Setup(h => h.Verify("ChangeMe!123", "hash")).Returns(true);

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
                "sess",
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

        var handler = new LoginHandler(tenant.Object, users.Object, hasher.Object, sessions.Object, audit.Object);

        var result = await handler.HandleAsync(new LoginCommand("admin@oak.schools.local", "ChangeMe!123"));

        Assert.True(result.Succeeded);
        Assert.Equal("sess", result.Value!.SessionId);
        Assert.Equal("light", result.Value.PreferredTheme);
        sessions.VerifyAll();
    }

    [Fact]
    public async Task Login_returns_user_preferred_theme()
    {
        var tenantId = Guid.CreateVersion7();
        var tenant = new Mock<ICurrentTenant>();
        tenant.SetupGet(t => t.IsResolved).Returns(true);
        tenant.SetupGet(t => t.TenantId).Returns(tenantId);

        var user = UserAccount.CreateLocal("teacher@oak.schools.local", "Teacher", "hash", "en");
        user.AssignRole(RoleNames.Teacher);
        user.SetPreferredTheme(UiThemes.Dark);

        var users = new Mock<ISchoolUserRepository>();
        users.Setup(u => u.GetByEmailAsync("teacher@oak.schools.local", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        users.Setup(u => u.UpdateAsync(user, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var hasher = new Mock<IPasswordHasher>();
        hasher.Setup(h => h.Verify("ChangeMe!123", "hash")).Returns(true);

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
                "sess-dark",
                user.Id,
                tenantId,
                user.Email,
                user.DisplayName,
                [RoleNames.Teacher],
                "en",
                DateTimeOffset.UtcNow.AddHours(8)));

        var handler = new LoginHandler(
            tenant.Object,
            users.Object,
            hasher.Object,
            sessions.Object,
            Mock.Of<IAuditWriter>());

        var result = await handler.HandleAsync(new LoginCommand("teacher@oak.schools.local", "ChangeMe!123"));

        Assert.True(result.Succeeded);
        Assert.Equal(UiThemes.Dark, result.Value!.PreferredTheme);
    }
}
